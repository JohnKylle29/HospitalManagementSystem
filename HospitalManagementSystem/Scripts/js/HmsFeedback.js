const HmsFeedback = (() => {
    const pending = new WeakSet();
    const clearField = new WeakMap();
    let confirming = false;
    let fieldSequence = 0;

    function element(tag, className, text) {
        const node = document.createElement(tag);
        node.className = className;
        if (text) node.textContent = text;
        return node;
    }

    function notice(text, kind = 'error', scope = null) {
        const modal = document.querySelector('.modal.show .modal-body');
        const target = scope || (kind !== 'success' && modal) || document.getElementById('hms-notices');
        if (!target) return;

        const message = element('div', `hms-notice hms-notice--${kind}`);
        const body = element('span', 'hms-notice-copy');
        body.setAttribute('role', kind === 'error' ? 'alert' : 'status');
        const symbol = element('span', 'hms-notice-symbol');
        symbol.setAttribute('aria-hidden', 'true');
        const dismiss = element('button', 'btn-close');
        dismiss.type = 'button';
        dismiss.setAttribute('aria-label', 'Dismiss message');
        dismiss.addEventListener('click', () => message.remove());
        if (target.id !== 'hms-notices') target.querySelector('.hms-notice')?.remove();
        message.append(symbol, body, dismiss);
        target.prepend(message);
        body.textContent = text;
        if (kind === 'success' && target.id === 'hms-notices') {
            window.setTimeout(() => {
                if (!message.contains(document.activeElement)) message.remove();
            }, 6500);
        }
    }

    function result(response, success, failure, knownMessages = []) {
        if (response?.success) {
            notice(success, 'success');
        } else {
            const message = response?.message;
            notice(knownMessages.includes(message) ? message : failure);
        }
    }

    function field(input, text, focus = false) {
        if (!input) {
            notice(text);
            return;
        }

        if (input.dataset.hmsFeedback) {
            const existing = document.getElementById(input.dataset.hmsFeedback);
            if (existing) {
                existing.textContent = text;
                if (focus) input.focus();
                return;
            }
        }

        const feedback = element('div', 'hms-field-feedback', text);
        feedback.id = `hms-field-feedback-${++fieldSequence}`;
        const previousDescription = input.getAttribute('aria-describedby');
        input.dataset.hmsFeedback = feedback.id;
        input.setAttribute('aria-invalid', 'true');
        input.setAttribute('aria-describedby', [previousDescription, feedback.id].filter(Boolean).join(' '));
        (input.closest('.input-group') || input).after(feedback);

        const clear = () => {
            feedback.remove();
            delete input.dataset.hmsFeedback;
            input.removeAttribute('aria-invalid');
            if (previousDescription) input.setAttribute('aria-describedby', previousDescription);
            else input.removeAttribute('aria-describedby');
            input.removeEventListener('input', clear);
            clearField.delete(input);
        };
        clearField.set(input, clear);
        input.addEventListener('input', clear);
        if (focus) input.focus();
    }

    function validationMessage(input) {
        const label = (input.labels?.[0]?.textContent || input.getAttribute('aria-label') || 'this field').trim().toLowerCase();
        if (input.validity.badInput && input.type === 'number') return 'Enter a number.';
        if (input.validity.valueMissing) {
            if (input.dataset.requiredMessage) return input.dataset.requiredMessage;
            if (input.tagName === 'SELECT') return `Select ${label === 'this field' ? 'an option' : 'a ' + label}.`;
            return `Enter ${label === 'this field' ? 'a value' : 'the ' + label}.`;
        }
        if (input.validity.typeMismatch && input.type === 'email') return 'Enter an email address such as name@example.com.';
        if (input.validity.rangeUnderflow && input.type === 'number') return `Enter a value of ${input.min} or more.`;
        if (input.validity.stepMismatch && input.dataset.stepMessage) return input.dataset.stepMessage;
        return input.validationMessage;
    }

    function showFieldErrors(form, errors) {
        let handled = false;
        for (const [name, message] of Object.entries(errors || {})) {
            const input = form.elements.namedItem(name);
            if (!input) continue;
            field(input, message, !handled);
            handled = true;
        }
        return handled;
    }

    function begin(button) {
        if (!button || pending.has(button) || button.disabled) return null;
        pending.add(button);
        button.disabled = true;
        button.setAttribute('aria-busy', 'true');
        return () => {
            pending.delete(button);
            button.disabled = false;
            button.removeAttribute('aria-busy');
        };
    }

    function submit(button, options) {
        const end = begin(button);
        if (!end) return;
        return $.ajax(options).always(end);
    }

    function confirmAction({ title, message, action, cancel = 'Cancel', danger = false }) {
        if (confirming) return Promise.resolve(false);
        const dialog = element('dialog', 'hms-confirm');
        if (!dialog.showModal) {
            notice('This browser does not support the confirmation dialog. Open HMS in an up-to-date browser.');
            return Promise.resolve(false);
        }

        const trigger = document.activeElement;
        const parent = trigger.closest('.modal.show') || document.body;
        const heading = element('h2', 'hms-confirm-title', title);
        heading.id = 'hms-confirm-title';
        const description = element('p', '', message);
        description.id = 'hms-confirm-message';
        dialog.setAttribute('aria-labelledby', heading.id);
        dialog.setAttribute('aria-describedby', description.id);

        const controls = element('div', 'hms-confirm-actions');
        const cancelButton = element('button', 'btn btn-outline-secondary', cancel);
        cancelButton.autofocus = true;
        const acceptButton = element('button', danger ? 'btn btn-danger' : 'btn btn-primary', action);
        cancelButton.addEventListener('click', () => dialog.close());
        acceptButton.addEventListener('click', () => dialog.close('accepted'));
        controls.append(cancelButton, acceptButton);
        dialog.append(heading, description, controls);
        parent.append(dialog);
        confirming = true;

        return new Promise(resolve => {
            const cancelIfParentCloses = () => { if (dialog.open) dialog.close(); };
            parent.addEventListener('hide.bs.modal', cancelIfParentCloses);
            // Escape dismisses the confirmation without dismissing an underlying Bootstrap modal.
            dialog.addEventListener('keydown', event => {
                if (event.key === 'Escape') event.stopPropagation();
            });
            dialog.addEventListener('close', () => {
                const accepted = dialog.returnValue === 'accepted';
                parent.removeEventListener('hide.bs.modal', cancelIfParentCloses);
                dialog.remove();
                confirming = false;
                if (trigger.isConnected && !trigger.disabled) trigger.focus();
                else document.getElementById('content-area')?.focus();
                resolve(accepted);
            }, { once: true });
            dialog.showModal();
        });
    }

    let firstInvalid = null;
    document.addEventListener('invalid', event => {
        const input = event.target;
        if (!input.closest('.hms-auth, #content-area')) return;
        event.preventDefault();
        field(input, validationMessage(input));
        if (!firstInvalid) {
            firstInvalid = input;
            queueMicrotask(() => {
                firstInvalid.focus();
                firstInvalid = null;
            });
        }
    }, true);

    document.addEventListener('hidden.bs.modal', event => {
        event.target.querySelectorAll('.hms-notice').forEach(message => message.remove());
        event.target.querySelectorAll('[data-hms-feedback]').forEach(input => clearField.get(input)?.());
    });

    return { notice, result, field, showFieldErrors, begin, submit, confirmAction };
})();
