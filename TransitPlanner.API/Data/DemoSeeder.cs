using Microsoft.EntityFrameworkCore;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Data;

public static class DemoSeeder
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Два одновременных запуска не должны дважды заполнить пустую базу.
        await db.Database.ExecuteSqlRawAsync("LOCK TABLE \"Stops\", \"TransportRoutes\" IN SHARE ROW EXCLUSIVE MODE", ct);
        if (await db.Stops.AnyAsync(ct) || await db.TransportRoutes.AnyAsync(ct))
        {
            Console.WriteLine("В базе уже есть записи. Данные не изменены.");
            return;
        }

        string[] names =
        [
            "Satbayev University", "Атакент", "КазНУ", "Центральный стадион",
            "Площадь Республики", "Зелёный базар", "Саяхат", "Орбита",
            "Сайран", "Парк Первого Президента", "ЦУМ", "Абая", "Достык",
            "Мега Алма-Ата", "Аэропорт", "Терминал внутренних рейсов", "Терминал международных рейсов"
        ];
        var stops = names.ToDictionary(name => name, name => new Stop { Name = name });
        db.Stops.AddRange(stops.Values);

        AddLine("12", ["Орбита", "Атакент", "Satbayev University", "Центральный стадион", "Абая", "Достык"], [8, 6, 4, 9, 5]);
        AddLine("32", ["Сайран", "Центральный стадион", "Площадь Республики", "Абая", "Зелёный базар", "Саяхат"], [13, 8, 4, 12, 6]);
        AddLine("45", ["Парк Первого Президента", "Мега Алма-Ата", "КазНУ", "Satbayev University", "Площадь Республики", "Достык"], [5, 10, 6, 9, 8]);
        AddLine("79", ["Сайран", "Атакент", "КазНУ", "ЦУМ", "Зелёный базар"], [12, 6, 18, 7]);
        AddLine("90", ["Терминал внутренних рейсов", "Аэропорт", "Терминал международных рейсов"], [4, 5]);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        Console.WriteLine("Демонстрационная сеть Алматы добавлена.");

        void AddLine(string number, string[] path, int[] intervals)
        {
            AddDirection(number, path, intervals, 0);
            AddDirection(number, path.Reverse().ToArray(), intervals.Reverse().ToArray(), 10);
        }

        void AddDirection(string number, string[] path, int[] intervals, int offset)
        {
            var route = new TransportRoute
            {
                Number = number,
                Name = $"{path[0]} — {path[^1]}",
                Direction = $"До остановки «{path[^1]}»"
            };
            int minutes = 0;
            for (int i = 0; i < path.Length; i++)
            {
                if (i > 0)
                    minutes += intervals[i - 1];

                route.RouteStops.Add(new RouteStop
                {
                    Stop = stops[path[i]], StopOrder = i + 1, MinutesFromStart = minutes
                });
            }

            for (int hour = 6; hour <= 21; hour++)
            {
                route.Schedules.Add(new Schedule { DepartureTime = new TimeOnly(hour, offset) });
                route.Schedules.Add(new Schedule { DepartureTime = new TimeOnly(hour, offset + 30) });
            }
            db.TransportRoutes.Add(route);
        }
    }
}
