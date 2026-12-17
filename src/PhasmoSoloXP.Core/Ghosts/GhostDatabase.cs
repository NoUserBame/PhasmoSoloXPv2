using PhasmoSoloXP.Core.Evidence;

namespace PhasmoSoloXP.Core.Ghosts;

public static class GhostDatabase
{
    private static HashSet<EvidenceType> E(params EvidenceType[] evidence) => [.. evidence];

    public const string SourceVersion = "Phasmophobia 0.15.1.0 (December 2025)";

    public static IReadOnlyList<GhostProfile> All { get; } =
    [
        new("Banshee", E(EvidenceType.Dots, EvidenceType.GhostOrb, EvidenceType.Ultraviolet),
            "Выбирает одну цель; порог охоты зависит от рассудка цели."),
        new("Dayan", E(EvidenceType.EmfLevel5, EvidenceType.GhostOrb, EvidenceType.SpiritBox),
            "Рядом ускоряется и чаще охотится на движущихся игроков; замедляется рядом с неподвижными."),
        new("Demon", E(EvidenceType.GhostWriting, EvidenceType.Ultraviolet, EvidenceType.FreezingTemperatures),
            "Может начать охоту при высоком рассудке; короткий интервал между охотами."),
        new("Deogen", E(EvidenceType.Dots, EvidenceType.GhostWriting, EvidenceType.SpiritBox),
            "Всегда отвечает на Spirit Box; быстро приближается издалека и резко замедляется рядом.",
            EvidenceType.SpiritBox),
        new("Gallu", E(EvidenceType.EmfLevel5, EvidenceType.Ultraviolet, EvidenceType.SpiritBox),
            "Соль может менять состояние: после воздействия скорость охоты меняется."),
        new("Goryo", E(EvidenceType.Dots, EvidenceType.EmfLevel5, EvidenceType.Ultraviolet),
            "D.O.T.S. виден только через видеокамеру; не меняет любимую комнату.",
            EvidenceType.Dots),
        new("Hantu", E(EvidenceType.GhostOrb, EvidenceType.Ultraviolet, EvidenceType.FreezingTemperatures),
            "Становится быстрее в холодных помещениях; при выключенном щитке может быть виден пар.",
            EvidenceType.FreezingTemperatures),
        new("Jinn", E(EvidenceType.EmfLevel5, EvidenceType.Ultraviolet, EvidenceType.FreezingTemperatures),
            "Может ускоряться при обнаружении игрока на расстоянии; способность зависит от включённого щитка."),
        new("Mare", E(EvidenceType.GhostWriting, EvidenceType.GhostOrb, EvidenceType.SpiritBox),
            "Чаще охотится в темноте; не включает обычные настенные выключатели."),
        new("Moroi", E(EvidenceType.GhostWriting, EvidenceType.FreezingTemperatures, EvidenceType.SpiritBox),
            "Проклинает через Spirit Box и ускоряется по мере снижения рассудка.",
            EvidenceType.SpiritBox),
        new("Myling", E(EvidenceType.GhostWriting, EvidenceType.EmfLevel5, EvidenceType.Ultraviolet),
            "Шаги во время охоты слышны на меньшем расстоянии."),
        new("Obake", E(EvidenceType.EmfLevel5, EvidenceType.GhostOrb, EvidenceType.Ultraviolet),
            "Может оставлять необычные отпечатки; ультрафиолет обязателен.",
            EvidenceType.Ultraviolet),
        new("Obambo", E(EvidenceType.GhostWriting, EvidenceType.Ultraviolet, EvidenceType.Dots),
            "Может резко менять скорость между состояниями во время охоты."),
        new("Oni", E(EvidenceType.Dots, EvidenceType.EmfLevel5, EvidenceType.FreezingTemperatures),
            "Более активен рядом с игроками; не создаёт воздушный шар при событии призрака."),
        new("Onryo", E(EvidenceType.GhostOrb, EvidenceType.FreezingTemperatures, EvidenceType.SpiritBox),
            "Пламя временно сдерживает охоты; серия погасших свечей может спровоцировать охоту."),
        new("Phantom", E(EvidenceType.Dots, EvidenceType.Ultraviolet, EvidenceType.SpiritBox),
            "Исчезает на короткое время после фотосъёмки во время события."),
        new("Poltergeist", E(EvidenceType.GhostWriting, EvidenceType.Ultraviolet, EvidenceType.SpiritBox),
            "Может одновременно бросить несколько предметов."),
        new("Raiju", E(EvidenceType.Dots, EvidenceType.EmfLevel5, EvidenceType.GhostOrb),
            "Ускоряется рядом с работающей электроникой."),
        new("Revenant", E(EvidenceType.GhostWriting, EvidenceType.GhostOrb, EvidenceType.FreezingTemperatures),
            "Медленно движется без цели и резко ускоряется, обнаружив игрока."),
        new("Shade", E(EvidenceType.GhostWriting, EvidenceType.EmfLevel5, EvidenceType.FreezingTemperatures),
            "Менее активен рядом с игроками; не начинает охоту в одной комнате с игроком."),
        new("Spirit", E(EvidenceType.GhostWriting, EvidenceType.EmfLevel5, EvidenceType.SpiritBox),
            "Благовоние блокирует охоту дольше, чем у большинства призраков."),
        new("Thaye", E(EvidenceType.Dots, EvidenceType.GhostWriting, EvidenceType.GhostOrb),
            "Стареет со временем, становясь медленнее и менее активным."),
        new("The Mimic", E(EvidenceType.Ultraviolet, EvidenceType.FreezingTemperatures, EvidenceType.SpiritBox),
            "Копирует особенности другого призрака; всегда создаёт фальшивые призрачные огоньки.",
            FakeEvidence: E(EvidenceType.GhostOrb)),
        new("The Twins", E(EvidenceType.EmfLevel5, EvidenceType.FreezingTemperatures, EvidenceType.SpiritBox),
            "Может взаимодействовать с объектами в двух удалённых местах; охоты начинаются с разной скоростью."),
        new("Wraith", E(EvidenceType.Dots, EvidenceType.EmfLevel5, EvidenceType.SpiritBox),
            "Не оставляет следов в соли; может телепортироваться к игроку."),
        new("Yokai", E(EvidenceType.Dots, EvidenceType.GhostOrb, EvidenceType.SpiritBox),
            "Во время охоты плохо обнаруживает голос и электронику на расстоянии."),
        new("Yurei", E(EvidenceType.Dots, EvidenceType.GhostOrb, EvidenceType.FreezingTemperatures),
            "Может резко закрыть дверь и снизить рассудок игроков поблизости.")
    ];

    public static IReadOnlyList<EvidenceType> EvidenceTypes { get; } =
        Enum.GetValues<EvidenceType>();
}
