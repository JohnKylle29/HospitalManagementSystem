(() => {
    const form = document.getElementById('loginForm');
    const feedback = document.getElementById('hms-auth-feedback');

    try {
        if (sessionStorage.getItem('hms-registration-complete')) {
            sessionStorage.removeItem('hms-registration-complete');
            HmsFeedback.notice('Account created. You can sign in now.', 'success', feedback);
        }
    } catch {
        // Sign-in remains available when session storage is disabled.
    }

    form.addEventListener('submit', async event => {
        event.preventDefault();
        const username = form.elements.Username;
        const password = form.elements.Password;
        if (!username.value.trim() || !password.value.trim()) {
            const field = !username.value.trim() ? username : password;
            HmsFeedback.field(field, field === username ? 'Enter your username.' : 'Enter your password.');
            field.focus();
            return;
        }

        const end = HmsFeedback.begin(form.querySelector('[type="submit"]'));
        if (!end) return;
        feedback.replaceChildren();
        let signedIn = false;
        try {
            const response = await fetch('/Login/AuthLogin', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ Username: username.value.trim(), Password: password.value.trim() })
            });
            if (!response.ok) throw new Error('Sign-in request failed');
            const result = await response.json();
            if (result.success) {
                signedIn = true;
                window.location.assign('/Dashboard');
            } else {
                const message = result.message === 'Invalid username or password.'
                    ? 'Check your username and password, then try again.'
                    : 'Unable to sign in right now. Try again.';
                HmsFeedback.notice(message, 'error', feedback);
            }
        } catch {
            HmsFeedback.notice('Unable to sign in right now. Try again.', 'error', feedback);
        } finally {
            if (!signedIn) end();
        }
    });
})();
