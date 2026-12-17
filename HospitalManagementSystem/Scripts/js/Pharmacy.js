function previewPatientInPharmacy(caseId) {
    HmsWorkspace.showSupplyCase('Pharmacy', caseId);
}

async function saveGivenSupply(button) {
    const modal = button.closest('.modal');
    const caseId = modal.querySelector('#PCaseId').value;
    if (!caseId) {
        HmsFeedback.notice('Reopen the pharmacy case before marking supplies as dispensed.');
        return;
    }

    const end = HmsFeedback.begin(button);
    if (!end) return;
    try {
        const dispensing = await $.get('/Pharmacy/CheckIfMedicineGiven', { caseId });
        if (dispensing.isGiven) {
            HmsFeedback.notice('Supplies for this case are already marked as dispensed.', 'info');
            return;
        }

        const response = await $.get('/Pharmacy/GaveSupplies', { caseId });
        HmsFeedback.result(response, 'Supplies marked as dispensed.', 'Unable to update the dispensing status.');
        if (response.success) $(modal).modal('hide');
        await HmsWorkspace.refresh('#pharmacyTableContainer', '/Pharmacy/Pharmacy');
    } catch {
        HmsFeedback.notice('Unable to complete the dispensing request. Reopen the case to check its status.');
    } finally {
        end();
    }
}
