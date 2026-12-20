import { api } from './api.js';
import { $, button, el, busy, message, normalized, routeLabel, minutes } from './common.js';

const login = $('#login'), desk = $('#desk'), dialog = $('dialog'), editor = $('#editor');
const direction = $('#direction'), search = $('#search'), records = $('#records');
const status = $('#status'), formError = $('#formError'), save = $('#save');
const sections = {
    stops: { label:'Остановки', singular:'остановку', columns:['Название','Широта','Долгота'],
        values: s => [s.name,s.latitude,s.longitude] },
    routes: { label:'Маршруты', singular:'маршрут', columns:['№','Название','Направление','Состояние'],
        values: r => [r.number,r.name,r.direction,r.isActive ? 'Активен' : 'Отключён'] },
    points: { label:'Остановки маршрута', singular:'остановку маршрута', columns:['Позиция','Остановка','От начала'],
        values: p => [p.stopOrder,p.stopName,minutes(p.minutesFromStart)] },
    schedules: { label:'Расписание', singular:'отправление', columns:['№','Название','Направление','Отправление'],
        values: s => [s.routeNumber,s.routeName,s.direction,s.departureTime] }
};

let key = '', section = 'stops', routes = [], stops = [], rows = [], generation = 0;

function logout() {
    generation++;
    key = '';
    $('#key').value = '';
    dialog.close();
    desk.hidden = true;
    login.hidden = false;
    message($('#loginError'));
    records.replaceChildren();
    $('#key').focus();
}

$('#logout').onclick = logout;
window.addEventListener('pagehide',logout);
login.onsubmit = async e => {
    e.preventDefault();
    const btn = login.querySelector('button');
    if (btn.disabled) return;
    const candidate = $('#key').value.trim();
    const version = ++generation;
    busy(btn,true);
    message($('#loginError'));
    try {
        await api('admin/verify',{method:'POST', key:candidate});
        if (version !== generation) return;
        key = candidate;
        $('#key').value = '';
        login.hidden = true;
        desk.hidden = false;
        changeSection('stops');
    } catch (error) {
        message($('#loginError'),error.message);
    } finally {
        busy(btn,false);
    }
};

function changeSection(name) {
    section = name;
    search.value = '';
    for (const tab of $('#tabs').children) tab.setAttribute('aria-pressed',String(tab.dataset.name === name));
    direction.hidden = !['points','schedules'].includes(section);
    load();
}

for (const [name, definition] of Object.entries(sections)) {
    const tab = button(definition.label, '', () => changeSection(name));
    tab.dataset.name = name;
    $('#tabs').append(tab);
}
const path = () => section === 'points' ? 'routes/' + direction.value + '/stops' : section;

async function load(success = '', routeId = direction.value) {
    const version = ++generation;
    $('#add').disabled = true;
    rows = [];
    records.replaceChildren(el('p','hint','Загрузка…'));
    message(status,success,'success');
    try {
        const linked = !direction.hidden;
        if (linked) {
            const [allRoutes, allStops] = await Promise.all([api('routes'),section === 'points' ? api('stops') : []]);
            if (version !== generation) return;
            routes = allRoutes;
            stops = allStops;
            direction.replaceChildren(...routes.map(r => new Option(routeLabel(r),r.id)));
            if (routes.some(r => String(r.id) === String(routeId))) direction.value = routeId;
            if (!routes.length || (section === 'points' && !stops.length)) {
                records.replaceChildren(el('p','hint','Сначала добавьте маршрут и остановки в соответствующих разделах.'));
                return;
            }
        }
        const data = await api(path() + (section === 'schedules' ? '?routeId=' + direction.value : ''));
        if (version !== generation) return;
        rows = data;
        $('#add').disabled = false;
        render();
    } catch (error) {
        if (version !== generation) return;
        records.replaceChildren(el('div','hint error',error.message,button('Повторить','text',() => load())));
    }
}
direction.onchange = () => { search.value = ''; load(); };
search.oninput = render;

function render() {
    if ($('#add').disabled) return;
    const { columns, values } = sections[section];
    const data = rows.filter(row => normalized(values(row).join(' ')).includes(normalized(search.value)));
    if (!data.length) {
        records.replaceChildren(el('p','hint',rows.length ? 'Ничего не найдено.' : 'Записей пока нет.'));
        return;
    }
    const table = el('table');
    const head = el('tr');
    for (const title of [...columns,'Действия']) head.append(el('th','',title));
    const body = el('tbody');
    data.forEach(row => {
        const tr = el('tr');
        values(row).forEach((value,i) => {
            const td = el('td','',String(value ?? '—'));
            td.dataset.label = columns[i];
            tr.append(td);
        });
        tr.append(el('td','row-actions',button('Изменить','text',() => open(row),'edit'),
            button('Удалить','text danger',() => open(row,true),'trash')));
        body.append(tr);
    });
    table.append(el('thead','',head),body);
    records.replaceChildren(table);
}

function field(name,label,value,options = {}) {
    const input = el(options.items ? 'select' : 'input');
    input.name = name;
    input.id = 'entry-' + name;
    if (options.items) input.append(...options.items);
    else input.type = options.type ?? 'text';
    if (input.type === 'checkbox') input.checked = value;
    else {
        input.required = !options.optional;
        input.value = value ?? '';
    }
    for (const attr of ['min','max','step','maxLength','disabled']) {
        if (options[attr] !== undefined) input[attr] = options[attr];
    }
    const title = el('label','',label);
    title.htmlFor = input.id;
    if (input.type === 'checkbox') {
        title.className = 'toggle';
        title.prepend(input);
        $('#inputs').append(title);
    } else $('#inputs').append(el('div','',title,input));
}

function fields(row) {
    if (section === 'stops') {
        field('name','Название',row?.name,{maxLength:150});
        field('latitude','Широта (необязательно)',row?.latitude,{type:'number', min:-90,max:90,step:'any',optional:true});
        field('longitude','Долгота (необязательно)',row?.longitude,{type:'number',min:-180,max:180,step:'any',optional:true});
    } else if (section === 'routes') {
        field('number','Номер автобуса',row?.number,{maxLength:20});
        field('name','Название маршрута',row?.name,{maxLength:150});
        field('direction','Направление',row?.direction,{maxLength:150});
        field('isActive','Активен',row?.isActive ?? true,{type:'checkbox'});
    } else {
        field('routeId','Маршрут',direction.value,{
            items:routes.map(r => new Option(routeLabel(r),r.id)), disabled: section === 'points'
        });
        if (section === 'points') {
            const last = rows.at(-1);
            field('stopId','Остановка',row?.stopId,{
                items:[new Option('Выберите остановку',''), ...stops.map(s => new Option(s.name,s.id))]
            });
            field('stopOrder','Порядковый номер',row?.stopOrder ?? (last?.stopOrder ?? 0) + 1,
                {type:'number',min:1,max:2147483647});
            field('minutesFromStart','Минут от начала',row?.minutesFromStart ?? (last ? '' : 0),
                {type:'number',min:0,max:2147483647});
            $('#inputs').append(el('small','muted','У первой остановки 0 минут. Далее время должно строго возрастать.'));
        } else {
            field('departureTime','Время отправления по Алматы',row?.departureTime,{type:'time',step:1});
        }
    }
}

function payload() {
    const data = {};
    for (const input of $('#inputs').querySelectorAll('input,select')) {
        if (input.disabled) continue;
        if (input.type === 'checkbox') data[input.name] = input.checked;
        else if (input.type === 'number' || input.tagName === 'SELECT') data[input.name] = input.value ? Number(input.value) : null;
        else {
            data[input.name] = input.value.trim();
            if (!data[input.name]) throw new Error('Заполните обязательные поля.');
        }
    }
    if (data.departureTime?.length === 5) data.departureTime += ':00';
    return data;
}

function open(row, removing = false) {
    const definition = sections[section];
    const title = removing ? 'Удалить' : row ? 'Изменить' : 'Добавить';
    $('#dialogTitle').textContent = title + ' ' + definition.singular + (removing ? '?' : '');
    save.className = removing ? 'primary destructive' : 'primary';
    save.textContent = removing ? 'Удалить' : 'Сохранить';
    message(formError);
    $('#inputs').replaceChildren();
    if (removing) {
        $('#inputs').append(el('strong','',definition.values(row).filter(v => v != null).join(' · ')),
            el('p','muted',section === 'routes' ? 'Позиции и расписание этого направления также будут удалены.' : 'Это действие нельзя отменить.'));
    } else fields(row);
    editor.onsubmit = e => {
        e.preventDefault();
        submit(row, removing);
    };
    dialog.showModal();
    $('#inputs').querySelector('input,select:not(:disabled)')?.focus();
}

async function submit(row, removing) {
    if (save.disabled) return;
    message(formError);
    busy(save,true);
    try {
        const method = removing ? 'DELETE' : row ? 'PUT' : 'POST';
        const data = removing ? undefined : payload();
        const result = await api(path() + (row ? '/' + row.id : ''), {method,data,key});
        if (!key) return;
        dialog.close();
        search.value = '';
        if (section === 'routes' && result) {
            direction.replaceChildren(new Option(routeLabel(result),result.id));
        }
        await load(removing ? 'Запись удалена.' : 'Изменения сохранены.',result?.routeId ?? direction.value);
    } catch (error) {
        message(formError,error.message);
    } finally {
        busy(save,false);
    }
}
$('#add').onclick = () => open();
$('#cancel').onclick = $('#close').onclick = () => { if (!save.disabled) dialog.close(); };
dialog.oncancel = e => { if (save.disabled) e.preventDefault(); };
