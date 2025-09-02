// Load Inpatients Partial View when submenu is clicked
function loadInPatientsPartial() {
    $.ajax({
        url: '/Inpatients/Inpatients',
        type: 'GET',
        success: function (data) {
            $("#InpatientsTableContainer").html(data);

            $('.discharge-btn').each(function () {
                var caseId = $(this).data('caseid');
                checkDischargeEligibility(caseId, this); // Pass the current button
            });
        },
        error: function () {
            alert("Error loading Inpatient records.");
        }
    });
}

// Preview IPD Patient and Latest Complaint by CaseId
function loadIPDPatientandComplaint(caseId) {
    if (!caseId) {
        alert("No Case ID provided.");
        return;
    }

    // Set the hidden field value for saving later
    $('#PCaseId').val(caseId);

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
            console.error("Error checking discharge eligibility for CaseID: " + caseId);
            $(buttonElement).prop('disabled', true); // fallback
        }
    });
}

// Release Function - Marks patient for release
function DischargePatient(caseId, btn) {
    var releasePatientData = {
        CaseId: caseId
    };

    $(btn).prop("disabled", true); // Disable only the clicked button

    $.ajax({
        url: '/Inpatients/DischargePatient',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(releasePatientData),
        success: function (response) {
            alert(response.message);
            if (response.success) {
                loadInPatientsPartial(); // Reload or update Inpatient records if needed
            }
        },
        error: function (xhr, status, error) {
            console.error("Save OPD Error:", xhr.responseText);
            alert("An error occurred while releasing the Patient.");
        },
        complete: function () {
            $(btn).prop("disabled", false); // Re-enable button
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
var suppliesData = [];

// Load Medical Supplies (fetch once and store)
function loadMedicalSupplies() {
    $.ajax({
        url: '/MedicalSupply/GetMedicalSupplies',
        type: 'GET',
        success: function (supplies) {
            suppliesData = supplies; // store suppliesData globally
        },
        error: function () {
            alert('Failed to load supplies.');
        }
    });
}

// Populate supplies into all <select> elements
function populateAllSelects() {
    $("#forChargingModal select[name='supplyName[]']").each(function () {
        populateSelectOptions($(this)); // Populate each select element with available supplies
    });
}

// Populate supplies into a specific select
function populateSelectOptions($select) {
    $select.empty();
    $select.append('<option value="" disabled selected>Select Supply</option>');

    suppliesData.forEach(function (supply) {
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
$(document).on('change', 'select[name="supplyName[]"]', function () {
    var selectedOption = $(this).find('option:selected');
    var availableQty = selectedOption.data('qty') || 0;

    $(this).closest('.supply-row').find('input[name="qtyAvailable[]"]').val(availableQty); // Display available quantity
});

// Add a new supply row dynamically
function addSupplyRow() {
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
    populateSelectOptions($("#supplyRowsContainer .supply-row:last select")); // Populate newly added select
}

// Remove a supply row
$(document).on('click', '.removeRowBtn', function () {
    $(this).closest('.supply-row').remove();
});

// When modal shows, initialize rows and load supplies
$('#forChargingModal').on('show.bs.modal', function () {
    $("#supplyRowsContainer").empty(); // Clear previous rows
    addSupplyRow(); // Add initial row
    loadMedicalSupplies(); // Load available medical supplies

});

// Initialize page on load
$(document).ready(function () {
    loadMedicalSupplies(); // Fetch available supplies
});

function saveSuppliesForIPDPatient() {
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
        if (!confirm("No diagnosis entered. Do you still want to proceed?")) {
            return;
        }
    }

    $('#supplyRowsContainer .supply-row').each(function () {
        var $row = $(this);
        var supplyId = $row.find('select[name="supplyName[]"]').val();
        var qtyUsed = parseInt($row.find('input[name="qtyUsed[]"]').val());
        var qtyAvailable = parseInt($row.find('input[name="qtyAvailable[]"]').val());

        if (!supplyId) {
            alert("Please select a supply.");
            stockIssue = true;
            return false; // break
        }

        if (isNaN(qtyUsed) || qtyUsed <= 0) {
            alert("Please enter a valid quantity used.");
            stockIssue = true;
            return false;
        }

        if (qtyAvailable < qtyUsed) {
            alert("Supply stock is not enough for one or more selected items.");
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

    var caseId = $('#PCaseId').val();
    if (!caseId) {
        alert('Case ID is missing.');
        return;
    }

    if (suppliesMap.size === 0 && diagnosis.length === 0) {
        alert('Please add at least one diagnosis or one supply.');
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

    $.ajax({
        url: '/Inpatients/SaveSupplies',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(dataToSend),
        success: function (response) {
            if (response.success) {
                alert('Supplies saved successfully!');
                $('#forChargingModal').modal('hide');
                $("#supplyUsageForm")[0].reset();
                loadMedicalSupplies(); // Refresh supplies
                loadInPatientsPartial(); // Refresh IPD list
                loadInPatientRecentSupplies(caseId);
            } else {
                alert(response.message);
            }
        },
        error: function () {
            alert('Failed to save supplies.');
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


