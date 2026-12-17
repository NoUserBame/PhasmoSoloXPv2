using System.Collections.ObjectModel;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows;
using System.Windows.Controls;
using PhasmoSoloXP.Core.Autonomy;
using PhasmoSoloXP.Core.Behavior;
using PhasmoSoloXP.Core.Difficulty;
using PhasmoSoloXP.Core.Evidence;
using PhasmoSoloXP.Core.Ghosts;
using PhasmoSoloXP.Core.Game;
using PhasmoSoloXP.Core.Inventory;
using PhasmoSoloXP.Core.Rooms;
using PhasmoSoloXP.Core.XP;

namespace PhasmoSoloXP.App;

public partial class MainWindow : Window
{
    private readonly EvidenceEngine _evidenceEngine = new();
    private readonly BehaviorEngine _behaviorEngine = new();
    private readonly RoomFinder _roomFinder = new();
    private readonly MapManager _mapManager = new();
    private readonly InventoryManager _inventoryManager = new();
    private readonly AutonomousController _autonomousController = new();
    private readonly InvestigationPlanner _investigationPlanner = new();
    private readonly GameProcessManager _gameProcessManager = new();
    private readonly ContractHistoryStore _historyStore = new(AppData.HistoryPath);
    private readonly SapiVoiceAssistant _voiceAssistant = new();
    private readonly List<ContractRecord> _history = [];
    private readonly List<RoomObservation> _roomObservations = [];
    private readonly ObservableCollection<EvidenceOption> _evidenceOptions = [];
    private readonly ObservableCollection<InventoryOption> _inventoryOptions = [];
    private OverlayWindow? _overlay;
    private AppSettings _settings = new();
    private DateTimeOffset? _startedAt;
    private string[]? _previousCandidateNames;
    private string? _selectedGhostName;
    private bool _loadingSettings = true;
    private GameConnectionStatus _gameConnection = new(
        GameConnectionState.Disconnected, "", null, "",
        "Игра не подключена.");
    private readonly DispatcherTimer _gameMonitor = new() { Interval = TimeSpan.FromSeconds(2) };

    public MainWindow()
    {
        InitializeComponent();
        MapPicker.ItemsSource = MapDatabase.Maps;
        MapPicker.SelectedIndex = 0;
        DifficultyPicker.ItemsSource = DifficultyManager.Profiles;
        DifficultyPicker.DisplayMemberPath = nameof(DifficultyProfile.DisplayName);
        DifficultyPicker.SelectedItem = DifficultyManager.GetProfile(InvestigationDifficulty.Professional);
        CustomEvidencePicker.ItemsSource = Enumerable.Range(0, 4).ToArray();
        CustomEvidencePicker.SelectedItem = 3;
        RoomSignalPicker.ItemsSource = Enum.GetValues<RoomSignal>()
            .Select(signal => new RoomSignalOption(signal, RoomFinder.DisplayName(signal))).ToArray();
        RoomSignalPicker.SelectedIndex = 0;
        RoomSignalPicker.DisplayMemberPath = nameof(RoomSignalOption.DisplayName);
        InventorySlotsPicker.ItemsSource = Enumerable.Range(1, 3).ToArray();
        InventorySlotsPicker.SelectedItem = 3;
        InventoryGoalPicker.ItemsSource = new[]
        {
            new InventoryGoalOption(InvestigationGoal.SearchForRoom, "Поиск комнаты"),
            new InventoryGoalOption(InvestigationGoal.FindMissingEvidence, "Поиск улик"),
            new InventoryGoalOption(InvestigationGoal.PrepareForHunt, "Подготовка к охоте")
        };
        InventoryGoalPicker.SelectedIndex = 0;
        InventoryGoalPicker.DisplayMemberPath = nameof(InventoryGoalOption.DisplayName);
        ModePicker.ItemsSource = new[]
        {
            new ModeOption(AutonomyMode.Manual, "Manual — только учёт"),
            new ModeOption(AutonomyMode.Assisted, "Assisted — подсказки, действие игрока"),
            new ModeOption(AutonomyMode.Autonomous, "Autonomous — недоступен")
        };
        ModePicker.SelectedIndex = 0;
        ModePicker.DisplayMemberPath = nameof(ModeOption.DisplayName);
        foreach (var equipment in Enum.GetValues<EquipmentType>())
        {
            var profile = EquipmentCatalog.All.Single(item => item.Equipment == equipment);
            _inventoryOptions.Add(new InventoryOption(equipment, profile.DisplayName));
        }
        InventoryList.ItemsSource = _inventoryOptions;

        foreach (var evidence in GhostDatabase.EvidenceTypes)
        {
            var option = new EvidenceOption(evidence);
            option.Changed += Evidence_Changed;
            _evidenceOptions.Add(option);
        }
        EvidenceList.ItemsSource = _evidenceOptions;
        FooterStatus.Text = GameVersionInfo.CheckFreshness(null).Message;
        RefreshProcesses();
        _gameMonitor.Tick += GameMonitor_Tick;
        _gameMonitor.Start();
        Closed += (_, _) => _gameMonitor.Stop();
        Loaded += MainWindow_Loaded;
        RefreshCandidates(announce: false);
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _history.AddRange(await _historyStore.LoadAsync());
            _settings = await AppData.LoadSettingsAsync();
            _loadingSettings = true;
            VoiceEnabled.IsChecked = _settings.VoiceEnabled;
            VoiceVolume.Value = Math.Clamp(_settings.VoiceVolume, 0, 100);
            VoiceRate.Value = Math.Clamp(_settings.VoiceRate, -5, 5);
            OverlayOpacity.Value = Math.Clamp(_settings.OverlayOpacity, 0.35, 1);
            _loadingSettings = false;
            UpdateStatistics();
            UpdateOverlay();
        }
        catch (Exception exception)
        {
            _loadingSettings = false;
            AppData.Log(exception);
            FooterStatus.Text = "Не удалось загрузить сохранённые данные. Подробности записаны в журнал ошибок.";
            MessageBox.Show(this, exception.Message, "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void EvidenceCheckbox_Changed(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox { DataContext: EvidenceOption option } checkbox)
            return;
        option.SetChecked(checkbox.IsChecked == true);
    }

    private void Evidence_Changed(object? sender, EventArgs e)
    {
        if (sender is not EvidenceOption option)
            return;
        var newlyChecked = option.IsChecked;
        RefreshCandidates(announce: true);
        if (newlyChecked)
            SpeakAsync($"Новая улика: {option.Evidence.DisplayName()}");
    }

    private void Difficulty_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (CustomEvidenceLabel is null)
            return;
        var isCustom = DifficultyPicker.SelectedItem is DifficultyProfile
            { Difficulty: InvestigationDifficulty.Custom };
        CustomEvidenceLabel.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;
        CustomEvidencePicker.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;
        if (DifficultyPicker.SelectedItem is DifficultyProfile profile)
        {
            var slots = profile.Difficulty == InvestigationDifficulty.Custom &&
                        CustomEvidencePicker.SelectedItem is int customSlots
                ? DifficultyManager.GetProfile(profile.Difficulty, customSlots).EvidenceSlots
                : profile.EvidenceSlots;
            DifficultyDataNote.Text =
                $"{profile.DisplayName}: {slots} улик. Подготовка, рассудок, скорость охоты и награды " +
                "для этой сложности не подтверждены источниками и не рассчитываются.";
        }
        RefreshCandidates(announce: true);
    }

    private void RefreshCandidates(bool announce)
    {
        if (CandidateList is null || DifficultyPicker.SelectedItem is not DifficultyProfile profile)
            return;

        var observed = _evidenceOptions.Where(option => option.IsChecked).Select(option => option.Evidence).ToArray();
        var customSlots = CustomEvidencePicker.SelectedItem is int slots ? slots : 3;
        var candidates = _evidenceEngine.FindCandidates(observed, profile.Difficulty, customSlots);
        CandidateList.ItemsSource = candidates;
        CandidateSummary.Text = candidates.Count == 0
            ? "Нет совпадений. Проверьте улики и выбранную сложность."
            : $"{candidates.Count} кандидатов · равный вес, не игровая вероятность";

        var names = candidates.Select(candidate => candidate.Ghost.Name).ToArray();
        if (announce && _previousCandidateNames is not null &&
            !_previousCandidateNames.SequenceEqual(names, StringComparer.Ordinal))
            SpeakAsync(candidates.Count == 0
                ? "Список кандидатов пуст"
                : $"Список кандидатов изменился. Осталось {candidates.Count}");
        _previousCandidateNames = names;

        if (candidates.Count > 0 && CandidateList.SelectedItem is null)
            CandidateList.SelectedIndex = 0;
        UpdateOverlay();
    }

    private void Candidate_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (CandidateList.SelectedItem is not GhostCandidate candidate)
        {
            BehaviorText.Text = "Наблюдения — дополнительная подсказка, а не доказательство.";
            BehaviorEvidenceText.Text = string.Empty;
            return;
        }

        BehaviorText.Text = _behaviorEngine.Describe(candidate.Ghost);
        BehaviorEvidenceText.Text = string.Join(" · ", _behaviorEngine.DescribeEvidence(candidate.Ghost));
        if (_settings.VoiceEnabled && _selectedGhostName is not null &&
            !StringComparer.Ordinal.Equals(_selectedGhostName, candidate.Ghost.Name))
            SpeakAsync($"Наиболее вероятный кандидат: {candidate.Ghost.Name}");
        _selectedGhostName = candidate.Ghost.Name;
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        _startedAt = DateTimeOffset.Now;
        SessionStatus.Text = $"Расследование начато · {_startedAt:HH:mm}";
        StartButton.IsEnabled = false;
        EndButton.IsEnabled = true;
    }

    private void AddRoomObservation_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(RoomInput.Text) ||
            RoomSignalPicker.SelectedItem is not RoomSignalOption selectedSignal)
        {
            MessageBox.Show(this, "Введите название комнаты и выберите тип наблюдения.",
                "Нужно указать комнату", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _roomObservations.Add(new RoomObservation(
            RoomInput.Text.Trim(), selectedSignal.Signal, DateTimeOffset.Now));
        RefreshRoomCandidates();
    }

    private void RefreshRoomCandidates()
    {
        var results = _roomFinder.Rank(_roomObservations);
        RoomCandidatesList.ItemsSource = results.Select(candidate =>
            $"{candidate.Room} · поддержка {candidate.RelativeSupportPercent:0}% · сигналов {candidate.IndependentSignals} · " +
            (candidate.MeetsHeuristicThreshold ? "нужно ручное подтверждение" : "данных мало")).ToArray();
    }

    private void RecordPassage_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(MapPicker.Text) ||
            string.IsNullOrWhiteSpace(PassageFromInput.Text) ||
            string.IsNullOrWhiteSpace(PassageToInput.Text))
        {
            MapRouteText.Text = "Укажите карту и обе комнаты для записи перехода.";
            return;
        }

        try
        {
            _mapManager.RecordPassage(MapPicker.Text, PassageFromInput.Text, PassageToInput.Text);
            MapRouteText.Text = $"Переход записан. Известно комнат: {_mapManager.GetKnownRooms(MapPicker.Text).Count}.";
        }
        catch (ArgumentException exception)
        {
            MapRouteText.Text = exception.Message;
        }
    }

    private void FindRoute_Click(object sender, RoutedEventArgs e)
    {
        var route = _mapManager.FindKnownRoute(MapPicker.Text, PassageFromInput.Text, PassageToInput.Text);
        MapRouteText.Text = route is null
            ? "Маршрут неизвестен. Исследуйте путь и запишите только наблюдённые переходы."
            : "Маршрут по записанным переходам: " + string.Join(" → ", route);
    }

    private void PlanInventory_Click(object sender, RoutedEventArgs e)
    {
        if (InventoryGoalPicker.SelectedItem is not InventoryGoalOption goal ||
            InventorySlotsPicker.SelectedItem is not int slots)
        {
            ShowInventoryError("Сначала выберите цель и количество предметов за поход.");
            return;
        }
        if (MapPicker.SelectedItem is null && string.IsNullOrWhiteSpace(MapPicker.Text))
        {
            ShowInventoryError("Выберите карту перед расчётом снаряжения.");
            return;
        }
        if (DifficultyPicker.SelectedItem is not DifficultyProfile)
        {
            ShowInventoryError("Выберите сложность перед расчётом снаряжения.");
            return;
        }
        if (_inventoryOptions.Count == 0)
        {
            ShowInventoryError("Список снаряжения пуст; данные предметов недоступны.");
            return;
        }

        try
        {
            var inventory = new InventorySnapshot(
                slots,
                _inventoryOptions.Where(item => item.IsAvailable).Select(item => item.Equipment).ToHashSet(),
                _inventoryOptions.Where(item => item.IsCarried).Select(item => item.Equipment).ToHashSet(),
                _inventoryOptions.Where(item => item.IsDeployed).Select(item => item.Equipment).ToHashSet());
            var observed = _evidenceOptions.Where(option => option.IsChecked)
                .Select(option => option.Evidence).ToHashSet();
            var candidates = CandidateList.Items.Cast<GhostCandidate>()
                .Select(candidate => candidate.Ghost)
                .ToArray();
            var profile = (DifficultyProfile)DifficultyPicker.SelectedItem;

            var plan = _inventoryManager.PlanForCandidates(
                inventory,
                goal.Goal,
                observed.ToArray(),
                candidates,
                profile.EvidenceSlots);

            var firstTrip = plan.FirstTrip.Count == 0 ? "ничего" :
                string.Join(", ", plan.FirstTrip.Select(EquipmentDisplayName));
            var laterTrips = plan.LaterTrips.Count == 0 ? "нет" :
                string.Join(", ", plan.LaterTrips.Select(EquipmentDisplayName));
            var unavailable = plan.Unavailable.Count == 0 ? "нет" :
                string.Join(", ", plan.Unavailable.Select(EquipmentDisplayName));
            var tripCount = plan.EstimatedTrips?.ToString() ?? "освободить слоты";
            InventoryPlanText.Text =
                $"Карта: {MapPicker.Text}. Сложность: {profile.DisplayName}. " +
                $"Уже есть: {string.Join(", ", plan.AlreadyHave.Select(EquipmentDisplayName).DefaultIfEmpty("ничего"))}. " +
                $"Приоритеты: {string.Join(", ", plan.PrioritizedItems.Select(item => $"{item.Priority}. {EquipmentDisplayName(item.Equipment)} ({item.Reason})"))}. " +
                $"Принести сейчас: {firstTrip}. Следующими походами: {laterTrips}. " +
                $"Недоступно: {unavailable}. Походов: {tripCount}. {plan.Explanation}";
        }
        catch (ArgumentException exception)
        {
            ShowInventoryError("Некорректные данные снаряжения: " + exception.Message, exception);
        }
        catch (InvalidOperationException exception)
        {
            ShowInventoryError("Не удалось построить план снаряжения: " + exception.Message, exception);
        }
        catch (Exception exception)
        {
            ShowInventoryError("Неожиданная ошибка расчёта снаряжения.", exception);
        }
    }

    private void ShowInventoryError(string message, Exception? exception = null)
    {
        if (exception is not null)
            AppData.Log(exception);
        InventoryPlanText.Text = "Ошибка расчёта: " + message;
        FooterStatus.Text = "Расчёт снаряжения остановлен; подробности записаны в журнал ошибок.";
    }

    private void StartBot_Click(object sender, RoutedEventArgs e)
    {
        if (ModePicker.SelectedItem is not ModeOption selectedMode)
            return;

        var confirmed = InvestigationConfirmed.IsChecked == true;
        var observation = new GameStateObservation(
            confirmed ? ObservedGamePhase.Investigation : ObservedGamePhase.Unknown,
            confirmed ? 1 : 0,
            confirmed,
            confirmed,
            DateTimeOffset.Now);
        var result = _autonomousController.Start(
            selectedMode.Mode, observation, DateTimeOffset.Now,
            hasValidatedVision: false, hasInputBackend: false);
        BotStatusText.Text = result.Message;
        LogDecision(result.Message);

        if (result.Status != ControllerStatus.Running ||
            selectedMode.Mode != AutonomyMode.Assisted)
        {
            CurrentActionText.Text = selectedMode.Mode == AutonomyMode.Autonomous
                ? "Автономное управление заблокировано до появления проверенного vision/input модулей."
                : "В ручном режиме бот не выполняет игровые действия.";
            return;
        }

        var observed = _evidenceOptions.Where(option => option.IsChecked).Select(option => option.Evidence).ToArray();
        var candidates = CandidateList.Items.Cast<GhostCandidate>().ToArray();
        var rooms = _roomFinder.Rank(_roomObservations);
        var step = _investigationPlanner.SuggestNext(
            ObservedGamePhase.Investigation, candidates, observed, rooms);
        CurrentActionText.Text = $"{step.Title}. {step.Reason}";
        LogDecision(CurrentActionText.Text);
    }

    private void PauseBot_Click(object sender, RoutedEventArgs e)
    {
        var now = DateTimeOffset.Now;
        var result = _autonomousController.Status == ControllerStatus.Paused
            ? _autonomousController.Resume(CreateCurrentObservation(now), now)
            : _autonomousController.Pause(now);
        BotStatusText.Text = result.Message;
        LogDecision(result.Message);
    }

    private void StopBot_Click(object sender, RoutedEventArgs e)
    {
        var result = _autonomousController.Stop(DateTimeOffset.Now);
        BotStatusText.Text = result.Message;
        CurrentActionText.Text = "Действие остановлено.";
        LogDecision(result.Message);
    }

    private void EmergencyStop_Click(object sender, RoutedEventArgs e)
    {
        var result = _autonomousController.EmergencyStop(DateTimeOffset.Now);
        BotStatusText.Text = result.Message;
        CurrentActionText.Text = "Аварийная остановка активна.";
        LogDecision(result.Message);
    }

    private GameStateObservation CreateCurrentObservation(DateTimeOffset now)
    {
        var confirmed = InvestigationConfirmed.IsChecked == true;
        return new GameStateObservation(
            confirmed ? ObservedGamePhase.Investigation : ObservedGamePhase.Unknown,
            confirmed ? 1 : 0,
            confirmed,
            confirmed,
            now);
    }

    private void LogDecision(string message)
    {
        DecisionLog.Items.Insert(0, $"{DateTimeOffset.Now:HH:mm:ss} · {message}");
        while (DecisionLog.Items.Count > 100)
            DecisionLog.Items.RemoveAt(DecisionLog.Items.Count - 1);
    }

    private static string EquipmentDisplayName(EquipmentType equipment) =>
        EquipmentCatalog.All.SingleOrDefault(item => item.Equipment == equipment)?.DisplayName
        ?? equipment.ToString();

    private async void End_Click(object sender, RoutedEventArgs e)
    {
        if (_startedAt is null)
            return;
        if (!int.TryParse(ContractExperience.Text, out var experience) || experience < 0)
        {
            MessageBox.Show(this, "Укажите неотрицательное целое значение XP.",
                "Некорректный опыт", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var candidate = CandidateList.SelectedItem as GhostCandidate;
        var record = new ContractRecord(
            DateTimeOffset.Now,
            MapPicker.Text.Trim(),
            RoomInput.Text.Trim(),
            candidate?.Ghost.Name ?? "Не указан",
            ContractSuccessful.IsChecked == true,
            experience,
            (DifficultyPicker.SelectedItem as DifficultyProfile)?.DisplayName ?? "Не указана",
            _startedAt is { } startedAt
                ? Math.Max(0, (DateTimeOffset.Now - startedAt).TotalMinutes)
                : 0);
        _history.Add(record);
        try
        {
            await _historyStore.SaveAsync(_history);
            UpdateStatistics();
            SessionStatus.Text = $"Контракт сохранён · {record.Experience} XP";
            _startedAt = null;
            StartButton.IsEnabled = true;
            EndButton.IsEnabled = false;
        }
        catch (Exception exception)
        {
            _history.Remove(record);
            AppData.Log(exception);
            FooterStatus.Text = "Не удалось сохранить историю контракта. Подробности записаны в журнал ошибок.";
            MessageBox.Show(this, exception.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenOverlay_Click(object sender, RoutedEventArgs e)
    {
        _overlay ??= new OverlayWindow();
        _overlay.Closed += (_, _) => _overlay = null;
        _overlay.Opacity = OverlayOpacity.Value;
        UpdateOverlay();
        _overlay.Show();
        _overlay.Activate();
    }

    private void RefreshProcesses_Click(object sender, RoutedEventArgs e) => RefreshProcesses();

    private void RefreshProcesses()
    {
        try
        {
            var processes = _gameProcessManager.FindProcesses();
            GameProcessPicker.ItemsSource = processes;
            GameProcessPicker.DisplayMemberPath = null;
            GameProcessPicker.SelectedIndex = processes.Count > 0 ? 0 : -1;
            GameProcessStatus.Text = processes.Count == 0
                ? "Phasmophobia.exe не запущен."
                : $"Найдено процессов: {processes.Count}. Выберите нужное окно.";
            if (processes.Count == 0)
                UpdateProcessConnection(new GameConnectionStatus(
                    GameConnectionState.Disconnected, "", null, "",
                    "Phasmophobia.exe не запущен."));
        }
        catch (Exception exception)
        {
            AppData.Log(exception);
            GameProcessStatus.Text = "Не удалось получить список процессов. Попробуйте обновить.";
            FooterStatus.Text = "Ошибка поиска процесса. Подробности в журнале ошибок.";
        }
    }

    private void ConnectProcess_Click(object sender, RoutedEventArgs e)
    {
        if (GameProcessPicker.SelectedItem is not GameProcessOption option)
        {
            GameProcessStatus.Text = "Сначала запустите игру и выберите процесс.";
            return;
        }

        try
        {
            UpdateProcessConnection(_gameProcessManager.Connect(option));
        }
        catch (Exception exception)
        {
            AppData.Log(exception);
            UpdateProcessConnection(new GameConnectionStatus(
                GameConnectionState.Lost, option.ProcessName, option.ProcessId, "",
                "Не удалось подключиться к выбранному процессу."));
        }
    }

    private void DisconnectProcess_Click(object sender, RoutedEventArgs e)
    {
        _gameMonitor.Stop();
        UpdateProcessConnection(new GameConnectionStatus(
            GameConnectionState.Disconnected, "", null, "",
            "Подключение отключено пользователем."));
        _gameMonitor.Start();
    }

    private void GameMonitor_Tick(object? sender, EventArgs e)
    {
        if (_gameConnection.State == GameConnectionState.Connected)
        {
            var checkedStatus = _gameProcessManager.Check(_gameConnection);
            if (checkedStatus.State != _gameConnection.State)
            {
                UpdateProcessConnection(checkedStatus);
                if (checkedStatus.State == GameConnectionState.Lost)
                    LogDecision("Потеряно подключение к процессу игры.");
            }
        }
    }

    private void UpdateProcessConnection(GameConnectionStatus status)
    {
        _gameConnection = status;
        GameProcessStatus.Text = status.DiagnosticMessage;
        GameProcessDetails.Text =
            $"Процесс: {status.ProcessName ?? "—"} · PID: {status.ProcessId?.ToString() ?? "—"} · " +
            $"Окно: {status.WindowTitle ?? "—"}";
        GameConnectionIndicator.Fill = status.State switch
        {
            GameConnectionState.Connected => new SolidColorBrush(Color.FromRgb(92, 211, 145)),
            GameConnectionState.Lost => new SolidColorBrush(Color.FromRgb(235, 100, 112)),
            GameConnectionState.Connecting => new SolidColorBrush(Color.FromRgb(244, 193, 92)),
            _ => new SolidColorBrush(Color.FromRgb(111, 119, 138))
        };
    }

    private void UpdateOverlay()
    {
        if (_overlay is null)
            return;
        var evidence = _evidenceOptions.Where(option => option.IsChecked)
            .Select(option => option.Evidence.DisplayName());
        var candidates = CandidateList?.Items.Cast<GhostCandidate>()
            .Select(candidate => $"{candidate.Ghost.Name} · {candidate.Probability:0}%") ?? [];
        _overlay.UpdateContent(evidence, candidates);
    }

    private void Capture_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_gameConnection.State == GameConnectionState.Connected &&
                _gameConnection.ProcessId is { } processId)
            {
                new CapturePreviewWindow(ScreenCaptureService.CaptureWindow(processId))
                    { Owner = this }.ShowDialog();
                return;
            }

            var dialog = new RegionDialog { Owner = this };
            if (dialog.ShowDialog() == true && dialog.SelectedRegion is { } region)
                new CapturePreviewWindow(ScreenCaptureService.Capture(region)) { Owner = this }.ShowDialog();
        }
        catch (Exception exception)
        {
            AppData.Log(exception);
            FooterStatus.Text = "Не удалось захватить область экрана. Проверьте координаты и журнал ошибок.";
            MessageBox.Show(this, exception.Message, "Ошибка захвата", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void VoiceSetting_Changed(object sender, RoutedEventArgs e)
    {
        if (_loadingSettings || VoiceEnabled is null)
            return;
        await SaveSettingsAsync();
    }

    private async void VoiceSetting_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loadingSettings || VoiceEnabled is null)
            return;
        await SaveSettingsAsync();
    }

    private async void OverlayOpacity_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_overlay is not null)
            _overlay.Opacity = OverlayOpacity.Value;
        if (!_loadingSettings && VoiceEnabled is not null)
            await SaveSettingsAsync();
    }

    private async Task SaveSettingsAsync()
    {
        _settings = new AppSettings(
            VoiceEnabled.IsChecked == true,
            (int)VoiceVolume.Value,
            (int)VoiceRate.Value,
            OverlayOpacity.Value);
        try
        {
            await AppData.SaveSettingsAsync(_settings);
        }
        catch (Exception exception)
        {
            AppData.Log(exception);
            FooterStatus.Text = "Не удалось сохранить настройки. Подробности записаны в журнал ошибок.";
        }
    }

    private void SpeakAsync(string message)
    {
        if (!_settings.VoiceEnabled)
            return;
        _ = SpeakWithErrorHandlingAsync(message);
    }

    private async Task SpeakWithErrorHandlingAsync(string message)
    {
        try
        {
            await _voiceAssistant.SpeakAsync(message, _settings.VoiceVolume, _settings.VoiceRate);
        }
        catch (Exception exception)
        {
            AppData.Log(exception);
            await Dispatcher.InvokeAsync(() =>
                FooterStatus.Text = "Голос SAPI недоступен. Проверьте наличие русского голоса в Windows.");
        }
    }

    private void UpdateStatistics()
    {
        var statistics = ExperienceTracker.Summarize(_history);
        StatisticsText.Text =
            $"Контракты: {statistics.Contracts} · Успех: {statistics.SuccessRatePercent:0.#}% · " +
            $"XP: {statistics.TotalExperience} · XP/мин: {statistics.ExperiencePerMinute:0.#}";
    }

    private sealed class EvidenceOption
    {
        public EvidenceOption(EvidenceType evidence) => Evidence = evidence;
        public EvidenceType Evidence { get; }
        private bool _isChecked;
        public bool IsChecked
        {
            get => _isChecked;
            set => SetChecked(value);
        }
        public string Name => Evidence.DisplayName();
        public event EventHandler? Changed;

        public void SetChecked(bool value)
        {
            if (_isChecked == value)
                return;
            _isChecked = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed record ModeOption(AutonomyMode Mode, string DisplayName);
    private sealed record RoomSignalOption(RoomSignal Signal, string DisplayName);
    private sealed record InventoryGoalOption(InvestigationGoal Goal, string DisplayName);

    private sealed class InventoryOption
    {
        public InventoryOption(EquipmentType equipment, string displayName)
        {
            Equipment = equipment;
            DisplayName = displayName;
        }

        public EquipmentType Equipment { get; }
        public string DisplayName { get; }
        public bool IsAvailable { get; set; }
        public bool IsCarried { get; set; }
        public bool IsDeployed { get; set; }
    }
}
