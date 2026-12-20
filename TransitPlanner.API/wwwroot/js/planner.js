import { api } from './api.js';
import { $, el, icon, button, message, busy, badge, now, localNow, shortTime, minutes } from './common.js';

const results = $('#results');
const warning = $('#warning');
const time = $('#time');
const find = $('#find');
let search;
let history = [];
const historyKey = 'transit.recent';
try {
    history = JSON.parse(localStorage.getItem(historyKey) || '[]')
        .filter(item => [item.from, item.to].every(s => Number.isInteger(s?.id) && typeof s.name === 'string')).slice(0, 3);
} catch { /* Хранилище браузера может быть отключено. */ }

function reset() {
    search?.abort();
    busy(find, false);
    message(warning);
    results.hidden = true;
    $('#board').hidden = false;
    $('#recent').hidden = !history.length;
    document.querySelectorAll('[aria-invalid]').forEach(node => node.removeAttribute('aria-invalid'));
}

function stopPicker(id) {
    const input = $('#' + id);
    const box = $('#' + id + 'Box');
    const list = box.querySelector('ul');
    const clear = box.querySelector('button');
    let selected = null, timer, controller, index = -1, matches = [];

    function close() {
        clearTimeout(timer);
        controller?.abort();
        list.hidden = true;
        matches = [];
        index = -1;
        input.setAttribute('aria-expanded', 'false');
        input.removeAttribute('aria-activedescendant');
    }
    function set(stop, value = '') {
        close();
        selected = stop;
        input.value = stop?.name ?? value;
        clear.hidden = !input.value;
        reset();
    }
    function highlight(i) {
        index = i;
        for (const row of list.children) row.setAttribute('aria-selected', String(row === list.children[i]));
        const active = list.children[i];
        input.setAttribute('aria-activedescendant', active.id);
        active.scrollIntoView({ block: 'nearest' });
    }
    async function show() {
        close();
        const request = new AbortController();
        controller = request;
        input.setAttribute('aria-expanded', 'true');
        list.hidden = false;
        list.replaceChildren(el('li','hint','Загрузка…'));
        try {
            const query = selected ? '' : input.value.trim();
            const items = await api('stops?search=' + encodeURIComponent(query), { signal: request.signal });
            if (request.signal.aborted) return;
            matches = items;
            list.replaceChildren();
            if (!items.length) list.append(el('li','hint','Остановка не найдена'));
            items.forEach((stop, i) => {
                const row = el('li','',icon('pin'),stop.name);
                row.id = id + 'Option' + i;
                row.setAttribute('role','option');
                row.addEventListener('click', () => set(stop));
                list.append(row);
            });
            if (query && items.length) highlight(0);
        } catch (error) {
            if (!request.signal.aborted) list.replaceChildren(el('li','error',error.message));
        }
    }
    input.addEventListener('input', () => {
        set(null, input.value);
        timer = setTimeout(show, 275);
    });
    input.addEventListener('focus', show);
    input.addEventListener('click', () => { if (list.hidden) show(); });
    input.addEventListener('keydown', e => {
        if (e.key === 'Escape' || e.key === 'Tab') close();
        if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
            e.preventDefault();
            if (list.hidden) return show();
            if (!matches.length) return;
            const delta = e.key === 'ArrowDown' ? 1 : -1;
            highlight(index < 0 && delta < 0 ? matches.length - 1 : (index + delta + matches.length) % matches.length);
        }
        if (e.key === 'Enter' && !list.hidden) {
            e.preventDefault();
            if (matches.length) set(matches[Math.max(0, index)]);
        }
    });
    list.addEventListener('mousedown', e => e.preventDefault());
    document.addEventListener('pointerdown', e => { if (!box.contains(e.target)) close(); });
    document.addEventListener('focusin', e => { if (!box.contains(e.target)) close(); });
    clear.onclick = () => {
        set(null);
        input.focus();
        if (list.hidden) show();
    };
    return { input, set, get value() { return selected; } };
}

const from = stopPicker('from');
const to = stopPicker('to');
$('#swap').onclick = () => {
    const old = from.value, text = from.input.value;
    from.set(to.value, to.input.value);
    to.set(old, text);
};
let live = true;
time.value = now();
time.onfocus = () => time.select();
time.oninput = () => {
    live = false;
    if (/^\d{4}$/.test(time.value)) time.value = time.value.slice(0,2) + ':' + time.value.slice(2);
    reset();
};
$('#now').onclick = () => { live = true; time.value = now(); reset(); };
$('#direct').onchange = () => {
    if (find.disabled) reset();
    else if (!results.hidden) $('#plan').requestSubmit();
};

function recent() {
    const area = $('#history');
    area.replaceChildren();
    $('#recent').hidden = !history.length || !results.hidden;
    for (const pair of history) {
        const btn = button('', 'outline', () => {
            from.set(pair.from);
            to.set(pair.to);
            $('#plan').requestSubmit();
        });
        btn.append(pair.from.name, icon('arrow'), pair.to.name);
        area.append(btn);
    }
}
function saveHistory(value) {
    history = value;
    try { localStorage.setItem(historyKey, JSON.stringify(history)); } catch { /* Работаем без истории на диске. */ }
    recent();
}
$('#forget').onclick = () => saveHistory([]);
recent();

function dayLabel(date, start) {
    return date.slice(0,10) === start.slice(0,10) ? '' : ' · завтра';
}

function timeline(trip, start) {
    const detail = el('div','detail');
    for (const [i, leg] of trip.segments.entries()) {
        const wait = i ? 'Пересадка, ожидание ' : 'До посадки ';
        detail.append(el('p','wait',icon('clock'),wait + minutes(leg.waitingMinutes)));
        const segment = el('div','segment');
        const point = (stamp, stop) => el('div','point',
            el('time','',shortTime(stamp) + dayLabel(stamp,start)), el('strong','',stop.name));
        segment.append(point(leg.departureTime,leg.fromStop),
            el('div','ride',badge(leg.routeNumber),leg.direction + ' · ' + minutes(leg.durationMinutes)));
        const stops = leg.stops.slice(1,-1);
        if (stops.length) {
            const mid = el('details','middle');
            mid.append(el('summary','','Промежуточные остановки (' + stops.length + ')'));
            for (const stop of stops) mid.append(el('div','via',stop.name));
            segment.append(mid);
        }
        segment.append(point(leg.arrivalTime,leg.toStop));
        detail.append(segment);
    }
    return detail;
}

function journey(trip, start) {
    const item = el('details','panel journey');
    const buses = el('div','buses');
    for (const leg of trip.segments) {
        if (buses.childElementCount) buses.append(icon('arrow'));
        buses.append(badge(leg.routeNumber));
    }
    const times = el('strong','times', shortTime(trip.departureTime), icon('arrow'), shortTime(trip.arrivalTime));
    if (dayLabel(trip.arrivalTime,start)) times.append(el('small','','На следующий день'));
    const duration = el('div','duration', el('strong','',minutes(trip.totalMinutes)));
    if (trip.isRecommended) duration.append(el('span','fast',icon('bolt'),'Самый быстрый'));
    const summary = el('summary','',buses,times,duration,
        el('div','meta',trip.transfers ? '1 пересадка' : 'Без пересадок',
            el('span','muted','Ожидание ' + minutes(trip.waitingMinutes))),
        el('span','more',el('span','','Подробнее'),icon('down')));
    item.append(summary,timeline(trip,start));
    item.ontoggle = () => { summary.querySelector('.more span').textContent = item.open ? 'Свернуть' : 'Подробнее'; };
    return item;
}

function invalid(input, text) {
    message(warning, text);
    input.setAttribute('aria-invalid','true');
    input.setAttribute('aria-describedby','warning');
}
$('#plan').onsubmit = async event => {
    event.preventDefault();
    if (find.disabled) return;
    reset();
    const a = from.value, b = to.value;
    if (!a) return invalid(from.input, 'Выберите остановку отправления из списка.');
    if (!b) return invalid(to.input, 'Выберите остановку назначения из списка.');
    if (a.id === b.id) return invalid(to.input, 'Остановки отправления и назначения должны отличаться.');
    if (!/^([01]\d|2[0-3]):[0-5]\d$/.test(time.value)) return invalid(time, 'Укажите время от 00:00 до 23:59.');
    const params = new URLSearchParams({fromStopId:a.id, toStopId:b.id, time:time.value, allowTransfers:!$('#direct').checked});
    const request = new AbortController();
    search = request;
    busy(find,true);
    try {
        const plan = await api('journeys/plan?' + params, {signal:request.signal});
        if (request.signal.aborted) return;
        live = false;
        $('#board').hidden = true;
        results.hidden = false;
        const back = button('К отправлениям','text',reset);
        results.replaceChildren(el('div','title',el('h2','','Варианты поездки'),back));
        if (!plan.journeys.length) {
            results.append(el('div','panel empty',icon('route'),el('h3','','Подходящих маршрутов не найдено'),
                $('#direct').checked ? 'Попробуйте разрешить пересадку.' : 'Попробуйте выбрать другие остановки или время.'));
        }
        for (const trip of plan.journeys) results.append(journey(trip, plan.requestedTime));
        const pair = {from:plan.fromStop, to:plan.toStop};
        saveHistory([pair,...history.filter(h => h.from.id !== a.id || h.to.id !== b.id)].slice(0,3));
    } catch (error) {
        if (!request.signal.aborted) message(warning,error.message);
    } finally {
        if (search === request) busy(find,false);
    }
};

const station = $('#station');
const board = $('#departures');
let departureRequest;
async function boardUpdate() {
    departureRequest?.abort();
    const request = new AbortController();
    departureRequest = request;
    board.setAttribute('aria-busy','true');
    try {
        if (!station.options.length) {
            const stops = await api('stops',{signal:request.signal});
            station.replaceChildren(...stops.map(s => new Option(s.name,s.id)));
        }
        if (!station.value) return board.replaceChildren(el('p','hint','Остановок пока нет.'));
        const data = await api('stops/' + station.value + '/departures?limit=4', {signal:request.signal});
        if (request.signal.aborted) return;
        board.replaceChildren();
        if (!data.length) board.append(el('p','hint','Нет ближайших отправлений.'));
        for (const d of data) {
            const wait = Math.ceil(d.waitingMinutes);
            const text = wait === 0 ? 'Сейчас' : 'Через ' + (wait >= 60 ? Math.floor(wait/60) + ' ч ' : '') + minutes(wait%60);
            const row = el('a','departure',badge(d.routeNumber),el('span','destination',d.terminalStop.name),
                el('span','eta',text),el('strong','',shortTime(d.departureTime) + dayLabel(d.departureTime,localNow())), icon('right'));
            row.href = '/routes.html?id=' + d.routeId;
            board.append(row);
        }
    } catch (error) {
        if (!request.signal.aborted) board.replaceChildren(el('div','hint error',error.message,button('Повторить','text',boardUpdate)));
    } finally {
        if (!request.signal.aborted) board.removeAttribute('aria-busy');
    }
}
station.onchange = boardUpdate;
boardUpdate();
setInterval(() => {
    if (live && document.activeElement !== time && !find.disabled) time.value = now();
    if (!document.hidden && !$('#board').hidden && !board.hasAttribute('aria-busy')) boardUpdate();
}, 60000);
