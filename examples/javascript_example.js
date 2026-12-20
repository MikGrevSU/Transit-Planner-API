// Запуск в Node.js 18+ или в консоли браузера при открытом локальном Swagger.
const api = "http://localhost:5080/api";

async function get(path) {
    const response = await fetch(api + path);
    const body = await response.json();
    if (!response.ok) throw new Error(body.detail ?? response.statusText);
    return body;
}

async function main() {
    const stops = await get("/stops");
    const from = stops.find(stop => stop.name === "Орбита");
    const to = stops.find(stop => stop.name === "Саяхат");
    if (!from || !to) throw new Error("Загрузите демонстрационные остановки.");

    const query = new URLSearchParams({ fromStopId: from.id, toStopId: to.id, time: "09:00" });
    const result = await get("/journeys/plan?" + query);
    console.log("Орбита → Саяхат. Вариантов", result.totalResults);
    for (const trip of result.journeys) {
        const lines = trip.segments.map(segment => segment.routeNumber).join(" → ");
        const transfer = trip.transfers ? trip.segments[0].toStop.name : "без пересадки";
        console.log("№", lines, transfer, "прибытие", trip.arrivalTime, "всего минут", trip.totalMinutes);
    }
}

main().catch(error => {
    console.error(error.message);
    if (typeof process !== "undefined") process.exitCode = 1;
});
