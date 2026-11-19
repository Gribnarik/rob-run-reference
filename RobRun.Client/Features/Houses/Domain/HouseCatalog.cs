using RobRun.Client.Contracts;

namespace RobRun.Client.Features.Houses.Domain;

public static class HouseCatalog
{
    private static IReadOnlyList<LocationDto> _prices = [];

    public static void Remember(IEnumerable<LocationDto> locations) =>
        _prices = locations.OrderBy(l => l.HousePrice).ToList();

    public static IReadOnlyList<LocationDto> Prices() => _prices;

    public static string Line() =>
        _prices.Count == 0
            ? "Каталог цен ещё не загружен"
            : string.Join("  <  ", _prices.Select(l => $"{l.Tier}: {l.HousePrice}"));
}
