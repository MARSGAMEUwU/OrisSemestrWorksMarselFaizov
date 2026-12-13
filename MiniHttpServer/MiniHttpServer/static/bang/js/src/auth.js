'use strict';
const form = $('auth-form');
const register = form.hasAttribute('data-register');
if (register) {
    const now = new Date();
    form.elements.birthDate.max = [now.getFullYear(), String(now.getMonth() + 1).padStart(2, '0'), String(now.getDate()).padStart(2, '0')].join('-');
}

form.addEventListener('submit', async event => {
    event.preventDefault();
    if (!form.reportValidity()) return;
    const values = Object.fromEntries(new FormData(form));
    if (register && values.password !== values.repeat) {
        status('Пароли не совпадают.', true);
        return;
    }
    delete values.repeat;
    $('submit').disabled = true;
    try {
        if (register) {
            await api('/account/register', values);
            go('login.html');
        } else {
            const { User } = await api('/account/login', values);
            if (User.EditorMod) go('index.html');
            else location.assign(base + '/account/profile');
        }
    } catch (error) {
        status(describe(error), true);
    } finally {
        $('submit').disabled = false;
    }
});
