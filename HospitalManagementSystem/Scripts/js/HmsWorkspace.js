const HmsWorkspace = (() => {
    const content = document.getElementById('content-area');
    const menu = document.getElementById('menu');
    const sidebar = document.getElementById('hms-sidebar');
    const workspace = document.getElementById('hms-workspace');
    const toggle = document.getElementById('hms-nav-toggle');
    const close = document.getElementById('hms-nav-close');
    const scrim = document.getElementById('hms-nav-scrim');
    const mobile = window.matchMedia('(max-width: 900px)');
    let current = 'dashboard';
    let navigation;
    const caseLoads = new WeakMap();

    function setNavigation(open) {
        if (open) sidebar.inert = false;
        document.body.classList.toggle('hms-nav-open', open);
        toggle.setAttribute('aria-expanded', String(open));
        scrim.hidden = !open;
        workspace.inert = open;
        if (open) close.focus();
        else if (sidebar.contains(document.activeElement) && mobile.matches) toggle.focus();
        sidebar.inert = mobile.matches && !open;
    }

    toggle.addEventListener('click', () => setNavigation(true));
    close.addEventListener('click', () => setNavigation(false));
    scrim.addEventListener('click', () => setNavigation(false));
    mobile.addEventListener('change', () => setNavigation(false));
    sidebar.addEventListener('keydown', event => {
        if (event.key === 'Escape' && !scrim.hidden) setNavigation(false);
    });
    setNavigation(false);

    function applyVisitActions(scope, section) {
        if (section === 'patients') disableOPDButtons();
        if (section === 'outpatients') {
            scope.querySelectorAll('.btn-for-ipd:not([data-hms-checked])').forEach(button => {
                button.dataset.hmsChecked = 'true';
                checkIfInpatient(button.dataset.patientId, button);
            });
        }
        if (section === 'inpatients') {
            scope.querySelectorAll('.discharge-btn:not([data-hms-checked])').forEach(button => {
                button.dataset.hmsChecked = 'true';
                checkDischargeEligibility(button.dataset.caseid, button);
            });
        }
    }

    function initialize(scope, section) {
        const table = scope.querySelector('table.hms-table');
        if (!table) return;
        if (!$.fn.dataTable) {
            applyVisitActions(table, section);
            return;
        }
        const actions = table.querySelector('thead th:last-child');
        const actionColumn = actions?.textContent.trim() === 'Actions' ? [{ targets: -1, orderable: false, searchable: false }] : [];
        $(table).DataTable({
            autoWidth: false,
            columnDefs: actionColumn,
            order: [[0, table.dataset.defaultOrder === 'desc' ? 'desc' : 'asc']],
            language: { emptyTable: table.dataset.emptyText || 'No records yet.', zeroRecords: 'No records match your search.' },
            drawCallback: function () { applyVisitActions(this.api().table().body(), section); }
        });
    }

    function destroyTable(scope) {
        const table = scope.querySelector('table.hms-table');
        if (table && $.fn.dataTable?.isDataTable(table)) $(table).DataTable().destroy();
    }

    async function refresh(selector, url) {
        const previous = content.querySelector(selector);
        if (!previous) return false;
        try {
            const response = await fetch(url);
            if (!response.ok) throw new Error('Module refresh failed');
            const fragment = document.createElement('template');
            fragment.innerHTML = await response.text();
            if (!previous.isConnected) return false;
            const replacement = fragment.content.querySelector(selector);
            if (!replacement) throw new Error('Module list missing');
            const restoreFocus = previous.contains(document.activeElement) || document.activeElement === document.body;
            destroyTable(previous);
            previous.replaceWith(replacement);
            initialize(replacement, current);
            if (restoreFocus) content.focus();
            return true;
        } catch {
            if (previous.isConnected) HmsFeedback.notice('The list could not be refreshed. Open this module again to retry.');
            return false;
        }
    }

    document.addEventListener('click', async event => {
        const link = event.target.closest('.load-content');
        if (!link) return;
        event.preventDefault();
        const { url, section } = link.dataset;
        if (!url || !section) return;
        navigation?.abort();
        const request = new AbortController();
        navigation = request;
        current = section;
        setNavigation(false);
        const match = Array.from(menu.querySelectorAll('[data-section]')).find(item => item.dataset.section === section);
        menu.querySelector('[aria-current]')?.removeAttribute('aria-current');
        match?.setAttribute('aria-current', 'page');
        document.getElementById('hms-current-section').textContent = (match || link).textContent.trim();
        content.setAttribute('aria-busy', 'true');
        destroyTable(content);
        content.innerHTML = '<p class="hms-state" role="status">Loading records…</p>';

        try {
            const response = await fetch(url, { signal: request.signal });
            if (response.redirected) {
                if (!request.signal.aborted) window.location.assign(response.url);
                return;
            }
            if (!response.ok) throw new Error('Module request failed');
            const markup = await response.text();
            if (request.signal.aborted) return;
            content.innerHTML = markup;
            initialize(content, section);
        } catch {
            if (!request.signal.aborted) {
                content.innerHTML = '<div class="hms-state" role="alert"><h1>Unable to load this module</h1><p>Select it again to retry.</p></div>';
            }
        } finally {
            if (!request.signal.aborted) {
                content.removeAttribute('aria-busy');
                content.focus();
            }
        }
    });

    async function showSupplyCase(module, caseId) {
        const modal = content.querySelector('#forSupplyUsedListModal');
        if (!modal) return;
        const request = Symbol();
        caseLoads.set(modal, request);
        const active = () => modal.isConnected && caseLoads.get(modal) === request;
        const action = modal.querySelector('.btn-save');
        const placeholder = modal.querySelector('#noRecentSupplies');
        const list = modal.querySelector('#recentSupplyList');
        const totalDisplay = modal.querySelector('#hms-payment-total');

        modal.querySelector('#PCaseId').value = caseId;
        modal.querySelector('[data-hms-case]').textContent = 'Case ID: ' + caseId;
        modal.querySelectorAll('input[readonly]').forEach(input => { input.value = ''; });
        action.disabled = true;
        list.replaceChildren();
        placeholder.style.display = '';
        placeholder.textContent = 'Loading supplies…';
        if (totalDisplay) totalDisplay.textContent = 'Total —';

        try {
            const patient = await $.get(`/${module}/GetPatientByCaseId`, { caseId });
            if (!active()) return;
            if (!patient) throw new Error('Missing case details');
            modal.querySelector('#PfirstName').value = patient.FirstName || '';
            modal.querySelector('#PmiddleName').value = patient.MiddleName || '';
            modal.querySelector('#PlastName').value = patient.LastName || '';
            const supplies = await $.get(`/${module}/GetPatientSupplyUsed`, { caseId });
            if (!active()) return;

            let total = 0;
            for (const supply of supplies) {
                const price = parseFloat(supply.Price).toFixed(2);
                const lineTotal = (supply.Quantity * price).toFixed(2);
                total += parseFloat(lineTotal);
                const item = document.createElement('li');
                item.className = 'list-group-item d-flex align-items-center px-2';
                const cells = [supply.SupplyName, supply.Quantity, '₱' + price, '₱' + lineTotal, supply.DateSupplied];
                const classes = ['col-3 fw-semibold', 'col-2 text-center', 'col-2 text-center', 'col-2 text-center', 'col-3 text-end text-muted small'];
                cells.forEach((value, index) => {
                    const cell = document.createElement('div');
                    cell.className = classes[index];
                    cell.textContent = value;
                    item.append(cell);
                });
                list.append(item);
            }
            placeholder.style.display = supplies.length ? 'none' : '';
            placeholder.textContent = 'No supplies recorded.';
            if (totalDisplay) totalDisplay.textContent = 'Total ₱' + total.toFixed(2);
            action.dataset.totalPrice = String(total);
            action.disabled = false;
        } catch {
            if (active()) placeholder.textContent = 'Unable to load case details. Close this window and open the case again.';
        }
    }

    return { refresh, showSupplyCase };
})();
