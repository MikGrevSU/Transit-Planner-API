export const $ = selector => document.querySelector(selector);

export function el(tag, cls = '', ...children) {
    const item = document.createElement(tag);
    if (cls) item.className = cls;
    item.append(...children);
    return item;
}

export function icon(name) {
    const ns = 'http://www.w3.org/2000/svg';
    const svg = document.createElementNS(ns, 'svg');
    const use = document.createElementNS(ns, 'use');
    use.setAttribute('href', '/assets/icons.svg#' + name);
    svg.append(use);
    svg.setAttribute('aria-hidden', 'true');
    return svg;
}

export function button(title, cls, action, symbol) {
    const btn = el('button', cls, title);
    btn.type = 'button';
    if (symbol) btn.prepend(icon(symbol));
    btn.addEventListener('click', action);
    return btn;
}

export function message(target, text = '', type = 'error') {
    target.hidden = !text;
    target.className = 'message ' + type;
    target.replaceChildren();
    if (text) target.append(icon(type === 'success' ? 'check' : 'info'), el('span','',text));
}

export function busy(btn, pending) {
    btn.disabled = pending;
    btn.setAttribute('aria-busy', String(pending));
}

export function badge(number) {
    return el('span', 'badge', icon('bus'), String(number));
}

export const shortTime = iso => iso.slice(11, 16);
export const minutes = n => Math.ceil(n) + ' мин';
export const routeLabel = route => '№ ' + route.number + ' · ' + route.name + ' · ' + route.direction;
export const normalized = text => text.toLowerCase().replaceAll('ё','е').trim();

// Время города независимо от часового пояса устройства.
export const localNow = () => new Date(Date.now() + 5 * 3600000).toISOString();
export const now = () => shortTime(localNow());

const links = [
    ['/', 'Планирование'], ['/routes.html', 'Маршруты'],
    ['/developers.html', 'Разработчикам'], ['/admin.html', 'Управление']
];
const header = el('div', 'wrap header-row');
const logo = el('a','brand', 'Transit Planner');
const mark = el('img');
mark.src = '/assets/logo.svg';
mark.alt = '';
logo.prepend(mark);
logo.href = '/';
const nav = el('nav');
nav.id = 'navigation';
nav.setAttribute('aria-label', 'Основное меню');
const toggle = button('', 'icon-button menu', () => showMenu(!nav.classList.contains('open')), 'menu');
toggle.setAttribute('aria-label','Меню');
toggle.setAttribute('aria-controls', nav.id);
function showMenu(open) {
    nav.classList.toggle('open', open);
    toggle.setAttribute('aria-expanded', String(open));
    toggle.replaceChildren(icon(open ? 'close' : 'menu'));
}
showMenu(false);
for (const [path, label] of links) {
    const link = el('a','',label);
    link.href = path;
    if (path === '/admin.html') link.prepend(icon('lock'));
    if (path === location.pathname.replace('index.html', '')) link.setAttribute('aria-current','page');
    nav.append(link);
}
header.append(logo, toggle, nav);
$('header').append(header);
document.addEventListener('keydown', e => {
    if (e.key === 'Escape' && nav.classList.contains('open')) {
        showMenu(false);
        toggle.focus();
    }
});
document.addEventListener('click', e => {
    if (!e.composedPath().includes(header) && nav.classList.contains('open')) showMenu(false);
});
document.querySelectorAll('[data-icon]').forEach(node => node.prepend(icon(node.dataset.icon)));
$('footer').append(el('div','wrap foot',icon('info'),'Учебные данные. Расписание отличается от реального.'));
