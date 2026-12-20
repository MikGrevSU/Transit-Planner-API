// Ключ передаётся только вызывающей страницей управления.
export async function api(path, { method = 'GET', data, key, signal } = {}) {
    const headers = { Accept: 'application/json' };
    if (key) headers['X-API-Key'] = key;
    if (data !== undefined) headers['Content-Type'] = 'application/json';

    let response;
    try {
        response = await fetch('/api/' + path, {
            method, headers, body: JSON.stringify(data), signal, cache: 'no-store', redirect: 'error'
        });
    } catch (error) {
        if (error.name === 'AbortError') throw error;
        throw new Error('Не удалось подключиться к серверу. Проверьте соединение и попробуйте ещё раз.');
    }
    if (response.status === 204) return null;
    const body = await response.json().catch(() => null);
    if (response.ok && body !== null) return body;

    const messages = {
        401: 'Неверный ключ администратора или доступ отключён.',
        500: 'Ошибка сервера. Повторите попытку позже.',
        503: 'База данных временно недоступна. Повторите попытку позже.'
    };
    const errors = Object.values(body?.errors ?? {}).flat();
    const message = messages[response.status] || errors.join(' ') || body?.detail || 'Не удалось получить данные.';
    const error = new Error(message);
    error.status = response.status;
    throw error;
}
