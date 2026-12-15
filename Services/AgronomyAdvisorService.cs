namespace Melaratsiya.Services;

public enum RiskLevel { Normal, Warning, Critical }

public record AdvisorVerdict(
    RiskLevel Level,
    string StatusTitle,
    string Recommendation,
    string BadgeColor
);

public class AgronomyAdvisorService
{
    public AdvisorVerdict AnalyzeWater(double depth, double? salinity)
    {
        bool highWater = depth < 1.5;     // Критическая глубина (< 1.5 м)
        bool highSalt = salinity > 4.0;   // Сильное засоление (> 4 dS/m)
        bool mediumSalt = salinity > 2.0; // Среднее засоление

        if (highWater && highSalt)
        {
            return new AdvisorVerdict(
                RiskLevel.Critical,
                "ХАТАРИ БАЛАНД: Шӯршавии дуюмдараҷа",
                "Сатҳи об ба реша хеле наздик (<1.5м) ва шӯршавӣ баланд аст. Фавран тоза кардани заҳкашҳо ва шустани шӯр зарур аст.",
                "#b5483a"
            );
        }

        if (highWater)
        {
            return new AdvisorVerdict(
                RiskLevel.Warning,
                "ДИҚҚАТ: Сатҳи об баланд аст",
                "Обҳои зеризаминӣ ба сатҳи хатарнок наздик шудаанд. Меъёри обёриро кам кунед ва ҳолати заҳкашҳоро санҷед.",
                "#d9822b"
            );
        }

        if (highSalt || mediumSalt)
        {
            return new AdvisorVerdict(
                RiskLevel.Warning,
                "ОГОҲӢ: Минерализатсияи баланд",
                $"Нишондиҳандаи шӯршавӣ ({salinity} dS/m) аз меъёр зиёд аст. Барои ин қитъа зироатҳои ба шӯрӣ тобоварро интихоб кунед.",
                "#d9822b"
            );
        }

        return new AdvisorVerdict(
            RiskLevel.Normal,
            "ҲОЛАТИ МУЪТАДИЛ",
            "Сатҳи обҳои зеризаминӣ ва шӯршавӣ дар доираи меъёри агротехникӣ қарор доранд.",
            "#23684f"
        );
    }
}