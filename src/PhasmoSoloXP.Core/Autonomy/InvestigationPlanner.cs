using PhasmoSoloXP.Core.Evidence;
using PhasmoSoloXP.Core.Rooms;

namespace PhasmoSoloXP.Core.Autonomy;

public sealed record InvestigationStep(string Title, string Reason, bool RequiresPlayerAction = true);

public sealed class InvestigationPlanner(EvidenceAdvisor? evidenceAdvisor = null)
{
    private readonly EvidenceAdvisor _evidenceAdvisor = evidenceAdvisor ?? new EvidenceAdvisor();

    public InvestigationStep SuggestNext(
        ObservedGamePhase phase,
        IReadOnlyList<GhostCandidate> candidates,
        IEnumerable<EvidenceType> observedEvidence,
        IReadOnlyList<RoomCandidate> roomCandidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(observedEvidence);
        ArgumentNullException.ThrowIfNull(roomCandidates);

        if (phase != ObservedGamePhase.Investigation)
            return new("Подтвердите этап игры", "Без подтверждённого расследования следующий игровой шаг неизвестен.");

        if (roomCandidates.Count == 0 || !roomCandidates.Any(candidate => candidate.MeetsHeuristicThreshold))
            return new("Исследуйте комнаты вручную", "Автораспознавание комнаты отсутствует; записывайте наблюдаемые сигналы.");

        if (candidates.Count == 0)
            return new("Перепроверьте отмеченные улики",
                "Сочетание улик не соответствует профилям; не выбирайте призрака до устранения противоречия.");

        var clues = observedEvidence.ToArray();
        if (candidates.Count == 1)
            return new("Проверьте журнал и завершите расследование вручную",
                "Остался один совместимый профиль, но подтверждение призрака остаётся за игроком.");

        var recommendation = _evidenceAdvisor.RecommendNext(candidates, clues);
        return recommendation is null
            ? new("Наблюдайте за поведением", "Доступные улики не разделяют текущих кандидатов; поведение не считается доказательством.")
            : new(
                $"Проверьте улику: {recommendation.Evidence.DisplayName()}",
                $"{recommendation.Explanation} Это рекомендация; игровое действие выполняет игрок.");
    }
}
