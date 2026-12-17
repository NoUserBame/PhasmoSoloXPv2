using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using PhasmoSoloXP.Core.Behavior;
using PhasmoSoloXP.Core.Evidence;
using PhasmoSoloXP.Core.Ghosts;
using PhasmoSoloXP.Core.Rooms;
using PhasmoSoloXP.Core.XP;

namespace PhasmoSoloXP.App;

public partial class MainWindow : Window
{
    private readonly EvidenceEngine _evidenceEngine = new();
    private readonly BehaviorEngine _behaviorEngine = new();
    private readonly ContractHistoryStore _historyStore = new(AppData.HistoryPath);
    private readonly SapiVoiceAssistant _voiceAssistant = new();
    private readonly List<ContractRecord> _history = [];
    private readonly ObservableCollection<EvidenceOption> _evidenceOptions = [];
    private OverlayWindow? _overlay;
    private AppSettings _settings = new();
    private DateTimeOffset? _startedAt;
    private string[]? _previousCandidateNames;
    private string? _selectedGhostName;
    private bool _loadingSettings = true;

    public MainWindow()
    {
        InitializeComponent();
        MapPicker.ItemsSource = MapDatabase.Maps;
        MapPicker.SelectedIndex = 0;
        DifficultyPicker.ItemsSource = Enum.GetValues<InvestigationDifficulty>();
        DifficultyPicker.SelectedItem = InvestigationDifficulty.Standard;
        CustomEvidencePicker.ItemsSource = Enumerable.Range(0, 4).ToArray();
        CustomEvidencePicker.SelectedItem = 3;

        foreach (var evidence in GhostDatabase.EvidenceTypes)
        {
            var option = new EvidenceOption(evidence);
            option.Changed += Evidence_Changed;
            _evidenceOptions.Add(option);
        }
        EvidenceList.ItemsSource = _evidenceOptions;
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
        var isCustom = DifficultyPicker.SelectedItem is InvestigationDifficulty.Custom;
        CustomEvidenceLabel.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;
        CustomEvidencePicker.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;
        RefreshCandidates(announce: true);
    }

    private void RefreshCandidates(bool announce)
    {
        if (CandidateList is null || DifficultyPicker.SelectedItem is not InvestigationDifficulty difficulty)
            return;

        var observed = _evidenceOptions.Where(option => option.IsChecked).Select(option => option.Evidence).ToArray();
        var customSlots = CustomEvidencePicker.SelectedItem is int slots ? slots : 3;
        var candidates = _evidenceEngine.FindCandidates(observed, difficulty, customSlots);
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
            experience);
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
        var dialog = new RegionDialog { Owner = this };
        if (dialog.ShowDialog() != true || dialog.SelectedRegion is not { } region)
            return;

        try
        {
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
            $"Контракты: {statistics.Contracts} · Успех: {statistics.SuccessRatePercent:0.#}% · XP: {statistics.TotalExperience}";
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
}
