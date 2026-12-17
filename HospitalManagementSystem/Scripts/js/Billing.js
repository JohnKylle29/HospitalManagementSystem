let billingListRefresh = Promise.resolve(false);

// Refresh the list with its current filter. Queue it behind any refresh already in progress.
function loadBillingList(checkbox = document.getElementById('showAllBillingRecords')) {
    billingListRefresh = billingListRefresh.then(() => {
        if (!checkbox?.isConnected) return false;
        const url = new URL(checkbox.dataset.billingUrl, window.location.href);
        url.searchParams.set('showAll', String(checkbox.checked));
        return HmsWorkspace.refresh('#billingTableContainer', url.href);
    });
    return billingListRefresh;
}

// Keep the checkbox selected after a successful refresh and restore its previous value on failure.
$(document).on('change', '#showAllBillingRecords', async function () {
    const list = document.getElementById('billingTableContainer');
    this.disabled = true;
    list.setAttribute('aria-busy', 'true');
    try {
        if (!await loadBillingList(this) && this.isConnected) {
            this.checked = document.getElementById('billingTableContainer').dataset.showAll === 'true';
        }
    } finally {
        this.disabled = false;
        list.removeAttribute('aria-busy');
        if (this.isConnected && (document.activeElement === document.body || document.activeElement === document.getElementById('content-area'))) {
            this.focus();
        }
    }
});

// Open the existing charge details for the selected case.
function previewPatientInBilling(caseId) {
    HmsWorkspace.showSupplyCase('Billing', caseId);
}

// Record payment through the existing workflow and update the selected billing list afterward.
async function savePAID(button) {
    const modal = button.closest('.modal');
    const caseId = modal.querySelector('#PCaseId').value;
    if (!caseId) {
        HmsFeedback.notice('Reopen the billing case before recording payment.');
        return;
    }

    const end = HmsFeedback.begin(button);
    if (!end) return;
    try {
        const payment = await $.get('/Billing/CheckIfAlreadyPaid', { caseId });
        if (payment.isPaid) {
            HmsFeedback.notice('Payment has already been recorded for this case.', 'info');
            await loadBillingList();
            return;
        }

        const dispensing = await $.get('/Billing/CheckMedicineGivenStatus', { caseId });
        if (!dispensing.success) {
            HmsFeedback.notice('Dispensing status could not be verified. Reopen the case before trying payment again.');
            return;
        }
        if (!dispensing.isGiven) {
            HmsFeedback.notice('Supplies haven’t been marked as dispensed. Ask Pharmacy to confirm dispensing before recording payment.', 'info');
            return;
        }

        const response = await $.get('/Billing/savePAIDPatient', {
            caseId,
            totalPrice: Number(button.dataset.totalPrice)
        });
        HmsFeedback.result(response, 'Payment recorded.', 'Unable to record the payment.');
        if (response.success) $(modal).modal('hide');
        await loadBillingList();
    } catch {
        HmsFeedback.notice('Unable to complete the payment request. Reopen the case to check its status.');
    } finally {
        end();
    }
}
