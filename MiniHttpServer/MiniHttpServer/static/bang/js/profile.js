const logout = document.querySelector('form');
logout.addEventListener('submit', async event => {
    event.preventDefault();
    try {
        const response = await fetch(logout.action, { method: 'POST' });
        if (response.ok) {
            location.assign('../');
            return;
        }
    } catch {
        // Allow retry after a network error.
    }
    alert('Не удалось выйти. Попробуйте ещё раз.');
});
