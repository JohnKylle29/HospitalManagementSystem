(() => {
    const form = document.getElementById('registrationForm');
    const feedback = document.getElementById('hms-auth-feedback');

    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (!form.checkValidity()) return;
        const password = document.getElementById('password').value;
        const confirmation = document.getElementById('confirm-password');
        if (password !== confirmation.value) {
            HmsFeedback.field(confirmation, 'Enter the same password in both fields.', true);
            return;
        }

        const end = HmsFeedback.begin(form.querySelector('[type="submit"]'));
        if (!end) return;
        feedback.replaceChildren();
        let created = false;
        try {
            const result = await $.ajax({
                url: '/Registration/SaveUser',
                type: 'POST',
                contentType: 'application/json',
                headers: { RequestVerificationToken: form.elements.__RequestVerificationToken.value },
                data: JSON.stringify({
                    FullName: $('#fullname').val(),
                    Username: $('#username').val(),
                    Email: $('#email').val(),
                    Password: password,
                    Department: $('#department').val()
                })
            });

            if (result.success) {
                created = true;
                try {
                    sessionStorage.setItem('hms-registration-complete', '1');
                } catch {
                    // Continue to sign-in when session storage is disabled.
                }
                window.location.assign('/Login/Login');
            } else if (!HmsFeedback.showFieldErrors(form, result.errors)) {
                HmsFeedback.notice(result.message || 'The account could not be created. Try again.', 'error', feedback);
            }
        } catch {
            HmsFeedback.notice('Account creation could not be confirmed. Try signing in with the username you just entered.', 'error', feedback);
        } finally {
            if (!created) end();
        }
    });
})();
