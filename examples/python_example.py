"""Запустите сервер, затем выполните python examples/python_example.py."""

import json
from urllib.parse import urlencode
from urllib.request import urlopen

API = "http://localhost:5080/api"


def get(path, **query):
    url = API + path
    if query:
        url += "?" + urlencode(query)
    with urlopen(url, timeout=10) as response:
        return json.load(response)


def main():
    stops = {stop["name"]: stop["id"] for stop in get("/stops")}
    if "Орбита" not in stops or "Саяхат" not in stops:
        raise SystemExit("Для этого примера нужны демонстрационные остановки Орбита и Саяхат.")

    plan = get("/journeys/plan", fromStopId=stops["Орбита"], toStopId=stops["Саяхат"], time="09:00")
    print(f"Орбита → Саяхат. Вариантов {plan['totalResults']}")
    for trip in plan["journeys"]:
        numbers = " → ".join(segment["routeNumber"] for segment in trip["segments"])
        transfer = trip["segments"][0]["toStop"]["name"] if trip["transfers"] else "без пересадки"
        print(f"№ {numbers}, {transfer}, прибытие {trip['arrivalTime']}, всего {trip['totalMinutes']} мин.")


if __name__ == "__main__":
    main()
