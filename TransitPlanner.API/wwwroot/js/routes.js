import { api } from './api.js';
import { $, el, icon, button, badge, normalized, shortTime, minutes, localNow } from './common.js';

const lines = $('#lines'), line = $('#line'), filter = $('#filter');
let routes = [], selected;
let version = 0;

function list() {
    const query = normalized(filter.value);
    const matches = routes.filter(r => normalized([r.name,r.number,r.direction,r.title].join(' ')).includes(query));
    lines.replaceChildren();
    if (!matches.length) {
        lines.append(el('p','hint','Маршруты не найдены.'));
        line.hidden = true;
        return;
    }
    line.hidden = false;
    const next = matches.includes(selected) ? selected : matches[0];
    for (const r of matches) {
        const btn = button('', 'line-row', () => {
            select(r);
            if (matchMedia('(max-width: 800px)').matches) line.scrollIntoView({block:'start'});
        });
        btn.append(badge(r.number), el('span','',el('strong','',r.title),el('small','',r.direction)),icon('right'));
        btn.dataset.id = r.id;
        lines.append(btn);
    }
    if (selected !== next || !line.querySelector('h2')) select(next);
    else markSelection();
}

function markSelection() {
    for (const btn of lines.children) btn.setAttribute('aria-pressed', String(btn.dataset.id === String(selected.id)));
}

function stopsSection(route) {
    const section = el('section','stops',el('h3','','Остановки'));
    const points = el('ol','path');
    if (!route.points.length) section.append(el('p','muted','Остановки ещё не добавлены.'));
    for (const p of route.points) {
        points.append(el('li','',p.stopName,el('span','muted',minutes(p.minutesFromStart))));
    }
    section.append(points);
    return section;
}

async function select(route) {
    selected = route;
    const id = ++version;
    history.replaceState(null,'','?id=' + route.id);
    markSelection();
    const heading = el('div','line-head',badge(route.number),
        el('div','',el('h2','',route.title),el('span','muted',route.direction)));
    const timetable = el('section','schedule',el('h3','','Расписание'));
    const loading = el('p','muted','Загружаем расписание…');
    timetable.append(loading);
    line.replaceChildren(heading,stopsSection(route),timetable);
    try {
        const items = await api('routes/' + route.id + '/schedule');
        if (id !== version) return;
        loading.remove();
        if (!items.length) return timetable.append(el('p','muted','Расписание ещё не добавлено.'));
        timetable.append(el('p','muted','Ежедневно с первой остановки · Время Алматы'));
        const times = el('div','times-grid');
        for (const item of items) {
            const t = item.departureTime;
            times.append(el('time','',t.endsWith(':00') ? t.slice(0,5) : t));
        }
        timetable.append(times);
    } catch (error) {
        if (id === version) loading.replaceWith(el('p','error',error.message,button('Повторить','text',() => select(route))));
        return;
    }
    if (!route.points.length) return;
    try {
        const departures = await api('stops/' + route.points[0].stopId + '/departures?limit=20');
        if (id !== version) return;
        const nearest = departures.filter(d => d.routeId === route.id).slice(0,3);
        if (nearest.length) {
            const next = el('div','upcoming',icon('clock'),'Ближайшие');
            for (const d of nearest) {
                const tomorrow = d.departureTime.slice(0,10) !== localNow().slice(0,10);
                next.append(el('strong','',shortTime(d.departureTime) + (tomorrow ? ' завтра' : '')));
            }
            heading.after(next);
        }
    } catch (error) {
        if (id === version) heading.after(el('p','error',error.message));
    }
}

async function load() {
    lines.replaceChildren(el('p','hint','Загружаем маршруты…'));
    try {
        const items = await api('routes');
        routes = await Promise.all(items.filter(r => r.isActive).map(async r => {
            const points = await api('routes/' + r.id + '/stops');
            const title = points.length > 1 ? points[0].stopName + ' — ' + points.at(-1).stopName : r.name;
            return {...r, points, title};
        }));
        const id = Number(new URLSearchParams(location.search).get('id'));
        selected = routes.find(r => r.id === id);
        list();
    } catch (error) {
        lines.replaceChildren(el('div','hint error',error.message,button('Повторить','text',load)));
    }
}
filter.oninput = list;
load();
