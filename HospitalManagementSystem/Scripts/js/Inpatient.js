// Load Inpatients Partial View when submenu is clicked
function loadInPatientsPartial() { return HmsWorkspace.refresh("#InpatientsTableContainer", "/Inpatients/Inpatients"); }

// Preview IPD Patient and Latest Complaint by CaseId
function loadIPDPatientandComplaint(caseId) {
    if (!caseId) {
        HmsFeedback.notice('Select an inpatient case from the list.');
        return;
    }

    // Set the hidden field value for saving later
    $('#PCaseId').val(caseId);
    $("[data-hms-case]").text("Case ID: " + caseId);

    $.ajax({
        url: '/Inpatients/GetPatientByCaseId',
        type: 'GET',
        data: { caseId: caseId },
        success: function (response) {
            if (response) {
                $("#PfirstName").val(response.FirstName || "");
                $("#PmiddleName").val(response.MiddleName || "");
                $("#PlastName").val(response.LastName || "");

                $("#latestComplainText").text(response.LatestComplain || "No complaints yet");
                $("#latestComplainDate").text("Date: " + (response.LatestComplainDate || "--"));

                $("#latestDiagnoseText").text(response.LatestDiagnose || "No diagnosis yet");
                $("#latestDiagnoseDate").text("Date: " + (response.LatestDiagnoseDate || "--"));

                loadInPatientRecentSupplies(caseId);

            } else {
                $("#PfirstName").val("");
                $("#PmiddleName").val("");
                $("#PlastName").val("");
                $("#latestComplainText").text("No complaints found");
                $("#latestComplainDate").text("Date: --");
                $("#latestDiagnoseText").text("No diagnosis found");
                $("#latestDiagnoseDate").text("Date: --");
            }
        },
        error: function () {
            $("#PfirstName").val("");
            $("#PmiddleName").val("");
            $("#PlastName").val("");
            $("#latestComplainText").text("Error retrieving complaint");
            $("#latestComplainDate").text("Date: --");
            $("#latestDiagnoseText").text("Error retrieving diagnosis");
            $("#latestDiagnoseDate").text("Date: --");
        }
    });
}

function checkDischargeEligibility(caseId, buttonElement) {
    $.ajax({
        url: '/Inpatients/CheckIsForDischargeStatus',
        type: 'GET',
        data: { caseId: caseId },
        success: function (response) {
            if (response.success && response.isForDischarge) {
                $(buttonElement).prop('disabled', false);
            } else {
                $(buttonElement).prop('disabled', true);
            }
        },
        error: function () {

            $(buttonElement).prop('disabled', true); // fallback
        }
    });
}

// Release Function - Marks patient for release
function DischargePatient(caseId, btn) {
    var releasePatientData = {
        CaseId: caseId
    };



    HmsFeedback.submit(btn, {
        url: '/Inpatients/DischargePatient',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(releasePatientData),
        success: function (response) {
            HmsFeedback.result(response, "Patient discharged.", "Unable to discharge the patient.");
            if (response.success) {
                loadInPatientsPartial(); // Reload or update Inpatient records if needed
            }
        },
        error: function (xhr, status, error) {

            HmsFeedback.notice('Discharge could not be confirmed. Check the Inpatients list before trying again.');
        }
    });
}

function loadInPatientRecentSupplies(caseId) {
    $.ajax({
        url: '/Inpatients/GetInPatientRecentSupplies',
        type: 'GET',
        data: { caseId: caseId },
        success: function (supplies) {
            var $list = $('#recentSupplyList');
            $list.empty();

            if (supplies.length === 0) {
                $('#noRecentSupplies').show();
                return;
            }

            $('#noRecentSupplies').hide();

            supplies.forEach(function (supply) {
                var item = `
                    <li class="list-group-item d-flex align-items-center px-2 supply-header">
                        <div class="col-4 fw-semibold">${supply.SupplyName}</div>
                        <div class="col-4 fw-semibold text-center">${supply.Quantity}</div>
                        <div class="col-4 fw-semibold text-end text-muted small">${supply.DateSupplied}</div>
                    </li>
                `;
                $list.append(item);
            });
        },
        error: function () {
            $('#recentSupplyList').empty();
            $('#noRecentSupplies').show().text('Error retrieving supplies.');
        }
    });
}

// Global variable to store supplies
var suppliesDataIPD = [];

// Load Medical Supplies (fetch once and store)
function loadMedicalSuppliesIPD() {
    $.ajax({
        url: '/MedicalSupply/GetMedicalSupplies',
        type: 'GET',
        success: function (supplies) {
            suppliesDataIPD = supplies;
            populateAllSelectsIPD();
        },
        error: function () {
            HmsFeedback.notice('Failed to load supplies.');
        }
    });
}

// Populate supplies into all <select> elements
function populateAllSelectsIPD() {
    $("[data-hms-visit='inpatients'] select[name='supplyName[]']").each(function () {
        populateSelectOptionsIPD($(this)); // Populate each select element with available supplies
    });
}

// Populate supplies into a specific select
function populateSelectOptionsIPD($select) {
    $select.empty();
    $select.append('<option value="" disabled selected>Select Supply</option>');

    suppliesDataIPD.forEach(function (supply) {
        $select.append(
            $('<option>', {
                value: supply.SupplyID,
                text: supply.SupplyName,
                'data-qty': supply.SupplyQty // Store available quantity within option
            })
        );
    });
}

// When user changes supply dropdown, show available quantity
$(document).on('change', '[data-hms-visit="inpatients"] select[name="supplyName[]"]', function () {
    var selectedOption = $(this).find('option:selected');
    var availableQty = selectedOption.data('qty') || 0;

    $(this).closest('.supply-row').find('input[name="qtyAvailable[]"]').val(availableQty); // Display available quantity
});

// Add a new supply row dynamically
function addSupplyRowIPD() {
    var newRow = `
        <div class="row mb-2 supply-row">
            <div class="col-md-4">
                <select class="form-select" name="supplyName[]">
                    <option value="" disabled selected>Select Supply</option>
                </select>
            </div>
            <div class="col-md-3">
                <input type="number" class="form-control" name="qtyUsed[]" placeholder="Qty Used" />
            </div>
            <div class="col-md-3">
                <input type="number" class="form-control" name="qtyAvailable[]" placeholder="Qty Available" disabled />
            </div>
            <div class="col-md-2">
                <button type="button" class="btn btn-danger btn-sm removeRowBtn">Remove</button>
            </div>
        </div>`;

    $("#supplyRowsContainer").append(newRow);
    populateSelectOptionsIPD($("#supplyRowsContainer .supply-row:last select")); // Populate newly added select
}

// Remove a supply row
$(document).on('click', '[data-hms-visit="inpatients"] .removeRowBtn', function () {
    $(this).closest('.supply-row').remove();
});

// When modal shows, initialize rows and load supplies
$(document).on('show.bs.modal', '[data-hms-visit="inpatients"]', function () {
    $("#supplyRowsContainer").empty(); // Clear previous rows
    $("#editDiagnoseRowsContainer").empty();
    loadMedicalSuppliesIPD(); // Load available medical supplies

});

$(document).on('click', '[data-hms-visit="inpatients"] #addSupplyBtn', function () { addSupplyRowIPD(); });

async function saveSuppliesForIPDPatient(button) {
    const caseId = $('#PCaseId').val();
    var suppliesMap = new Map();
    var stockIssue = false;

    var diagnosis = [];
    $('#editDiagnoseRowsContainer .diagnoseText').each(function () {
        var text = $(this).val().trim();
        if (text) {
            // Proper casing
            var formatted = text.charAt(0).toUpperCase() + text.slice(1).toLowerCase();
            diagnosis.push(formatted);
        }
    });

    if (diagnosis.length === 0) {
        if (!await HmsFeedback.confirmAction({ title: "Continue without a diagnosis?", message: "No diagnosis has been entered for this case.", action: "Continue without diagnosis", cancel: "Go back" })) {
            return;
        }
        if (!button.isConnected || $('#PCaseId').val() !== caseId) return;
    }

    $('#supplyRowsContainer .supply-row').each(function () {
        var $row = $(this);
        var supplyId = $row.find('select[name="supplyName[]"]').val();
        var qtyUsed = parseInt($row.find('input[name="qtyUsed[]"]').val());
        var qtyAvailable = parseInt($row.find('input[name="qtyAvailable[]"]').val());

        if (!supplyId) {
            HmsFeedback.field($row.find('select[name="supplyName[]"]')[0], 'Choose the supply used in this row.', true);
            stockIssue = true;
            return false; // break
        }

        if (isNaN(qtyUsed) || qtyUsed <= 0) {
            HmsFeedback.field($row.find('input[name="qtyUsed[]"]')[0], 'Enter a quantity greater than zero.', true);
            stockIssue = true;
            return false;
        }

        if (qtyAvailable < qtyUsed) {
            HmsFeedback.field($row.find('input[name="qtyUsed[]"]')[0], `Available stock: ${qtyAvailable}. Reduce the quantity used.`, true);
            stockIssue = true;
            return false;
        }

        // ✅ Combine duplicate supplies
        if (suppliesMap.has(supplyId)) {
            suppliesMap.set(supplyId, suppliesMap.get(supplyId) + qtyUsed);
        } else {
            suppliesMap.set(supplyId, qtyUsed);
        }
    });

    if (stockIssue) return;

    if (!caseId) {
        HmsFeedback.notice('Reopen the inpatient case before saving care.');
        return;
    }

    if (suppliesMap.size === 0 && diagnosis.length === 0) {
        HmsFeedback.notice('Add a diagnosis or a supply before saving the care record.');
        return;
    }

    var supplies = Array.from(suppliesMap.entries()).map(([supplyId, qty]) => ({
        SupplyID: supplyId,
        SupplyQty: qty
    }));

    var dataToSend = {
        CaseID: caseId,
        Supplies: supplies,
        Diagnosis: diagnosis
    };

    HmsFeedback.submit(button, {
        url: '/Inpatients/SaveSupplies',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(dataToSend),
        success: function (response) {
            if (response.success) {
                HmsFeedback.notice("Inpatient care recorded.", "success");
                $('#forChargingModal').modal('hide');
                $("#supplyUsageForm")[0].reset();
                loadInPatientsPartial(); // Refresh IPD list
                loadInPatientRecentSupplies(caseId);
            } else {
                HmsFeedback.notice("Unable to save the inpatient record.");
            }
        },
        error: function () {
            HmsFeedback.notice('The save could not be confirmed. Reopen this case and check the care record before retrying.');
        }
    });
}

// Add a Diagnose row in the form
function addDiagnoseRow() {
    var row = `
        <div class="input-group mb-2 diagnose-row">
            <input type="text" class="form-control diagnoseText" name="diagnosis[]" placeholder="Enter Diagnose" required />
            <button type="button" class="btn btn-danger removeDiagnoseBtn">Remove</button>
        </div>`;
    $('#editDiagnoseRowsContainer').append(row);
}

// Remove a Diagnose row
$(document).on('click', '.removeDiagnoseBtn', function () {
    $(this).closest('.diagnose-row').remove();
});

// Add a new Diagnose row when +Add Diagnose button is clicked
$(document).on('click', '#addEditDiagnoseBtn', function () {
    addDiagnoseRow();
});


