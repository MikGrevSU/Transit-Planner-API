import { api } from './api.js';
import { $, el, button, busy } from './common.js';

const base = location.origin + '/api';
function snippet(target, value) {
    const copy = button('Копировать', 'text', async () => {
        try {
            await navigator.clipboard.writeText(value);
            copy.textContent = 'Скопировано';
        } catch {
            const range = document.createRange();
            range.selectNodeContents(target.querySelector('code'));
            const selection = window.getSelection();
            selection.removeAllRanges();
            selection.addRange(range);
            copy.textContent = 'Нажмите Ctrl+C';
        }
        setTimeout(() => { copy.textContent = 'Копировать'; }, 2000);
    },'copy');
    target.replaceChildren(el('pre','',el('code','',value)),copy);
}
snippet($('#base'),base);

const endpoints = [
    ['stops', 'Остановки и поиск по названию'],
    ['routes', 'Направления маршрутов'],
    ['routes/{id}/stops', 'Последовательность остановок'],
    ['routes/{id}/schedule', 'Ежедневное расписание'],
    ['stops/{id}/departures', 'Ближайшие отправления'],
    ['stops/{id}/routes', 'Маршруты на остановке'],
    ['journeys/plan', 'Поездка по fromStopId, toStopId и времени HH:mm']
];
for (const [path, label] of endpoints) {
    $('#endpoints').append(el('div','endpoint',el('code','',el('b','','GET '),'/api/' + path),el('small','',label)));
}

const path = 'stops?search=' + encodeURIComponent('Абая');
const url = base + '/' + path;
const samples = {
    HTTP: 'GET ' + url,
    Python: 'import json\nfrom urllib.request import urlopen\n\nwith urlopen("' + url + '") as response:\n    print(json.load(response))',
    JavaScript: 'fetch("' + url + '")\n  .then(response => response.json())\n  .then(stops => console.log(stops));'
};
for (const [name,value] of Object.entries(samples)) {
    const tab = button(name,'',() => {
        for (const t of $('#languages').children) t.setAttribute('aria-pressed',String(t === tab));
        snippet($('#sample'),value);
    });
    $('#languages').append(tab);
}
$('#languages').firstElementChild.click();

async function run() {
    busy($('#repeat'), true);
    const output = $('#response');
    output.textContent = 'Загрузка…';
    try {
        snippet(output, JSON.stringify(await api(path),null,2));
    } catch (error) {
        output.replaceChildren(el('p','error',error.message));
    } finally {
        busy($('#repeat'),false);
    }
}
$('#repeat').onclick = run;
run();
