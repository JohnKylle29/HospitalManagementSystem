// Load Partial View when submenu is clicked
function loadOutPatientsPartial() {
    $.ajax({
        url: '/Outpatients/Outpatients',
        type: 'GET',
        success: function (data) {
            $("#OutpatientsTableContainer").html(data);

            // Call checkIfInpatient for each patient with their respective button
            $('#OutpatientsTableContainer .btn-for-ipd').each(function () {
                var patientId = $(this).data('patient-id');
                checkIfInpatient(patientId, this); // Disable the button if the patient is inpatient
            });
        },
        error: function () {
            alert("Error loading Outpatient records.");
        }
    });
}

// Function to check if a patient is inpatient
function checkIfInpatient(patientId, button) {
    $.ajax({
        url: '/Outpatients/CheckIsInpatient',
        type: 'GET',
        data: { patientId: patientId },
        success: function (isInpatient) {
            if (isInpatient) {
                $(button).prop('disabled', true); // Disable the button if the patient is inpatient
            }
        },
        error: function () {
            console.error('Failed to check inpatient status.');
        }
    });
}

// Preview Outpatient Latest Complaint
function loadOPDPatientandComplaint(caseId) {
    if (!caseId) {
        alert("No Case ID provided.");
        return;
    }

    // Set the hidden field value for saving later
    $('#PCaseId').val(caseId);

    $.ajax({
        url: '/Outpatients/GetPatientByCaseId',
        type: 'GET',
        data: { caseId: caseId },
        success: function (response) {
            if (response) {
                $("#PfirstName").val(response.FirstName || "");
                $("#PmiddleName").val(response.MiddleName || "");
                $("#PlastName").val(response.LastName || "");
                $("#latestComplainText").text(response.LatestComplain || "No complaints yet");
                $("#latestComplainDate").text("Date: " + (response.LatestComplainDate || "--"));

                loadOutPatientRecentSupplies(caseId);

            } else {
                $("#PfirstName").val("");
                $("#PmiddleName").val("");
                $("#PlastName").val("");
                $("#latestComplainText").text("No complaints found");
                $("#latestComplainDate").text("Date: --");
            }
        },
        error: function () {
            $("#PfirstName").val("");
            $("#PmiddleName").val("");
            $("#PlastName").val("");
            $("#latestComplainText").text("Error retrieving complaint");
            $("#latestComplainDate").text("Date: --");
        }
    });
}

// Save IPD Function
function saveIPD(patientId, btn) {
    var ipdData = { PatientId: patientId };

    $.ajax({
        url: '/Outpatients/SaveIPD',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(ipdData),
        success: function (response) {
            alert(response.message);
            if (response.success) {
                loadOutPatientsPartial(); // Reload OPD records if needed
            }
        },
        error: function (xhr, status, error) {
            console.error("Save OPD Error:", xhr.responseText);
            alert("An error occurred while saving the IPD data.");
        }
    });
}

// Load Recent Supplies
function loadOutPatientRecentSupplies(caseId) {
    $.ajax({
        url: '/Outpatients/GetOutPatientRecentSupplies',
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
var selectedSupplyIds = []; // Keeps track of selected supplies

// Load Medical Supplies (fetch once and store)
function loadMedicalSupplies() {
    $.ajax({
        url: '/MedicalSupply/GetMedicalSupplies',
        type: 'GET',
        success: function (supplies) {
            suppliesData = supplies; // Store supplies in global array
        },
        error: function () {
            alert('Failed to load supplies.');
        }
    });
}

// Populate supplies into all <select> elements
function populateAllSelects() {
    $("#forChargingModal select[name='supplyName[]']").each(function () {
        populateSelectOptions($(this));
    });
}

// Populate supplies into a specific select
function populateSelectOptions($select) {
    $select.empty();
    $select.append('<option value="" disabled selected>Select Supply</option>');

    suppliesData.forEach(function (supply) {
        // Disable supply options that have already been selected
        if (selectedSupplyIds.includes(supply.SupplyID)) {
            return;
        }

        $select.append(
            $('<option>', {
                value: supply.SupplyID,
                text: supply.SupplyName,
                'data-qty': supply.SupplyQty // Save quantity inside the option
            })
        );
    });
}

// When user changes supply dropdown, show available quantity
$(document).on('change', 'select[name="supplyName[]"]', function () {
    var selectedOption = $(this).find('option:selected');
    var availableQty = selectedOption.data('qty') || 0;

    // Update the Qty Available input
    $(this).closest('.supply-row').find('input[name="qtyAvailable[]"]').val(availableQty);

    // Add the selected supply ID to the array
    var supplyId = selectedOption.val();
    if (supplyId && !selectedSupplyIds.includes(supplyId)) {
        selectedSupplyIds.push(supplyId); // Mark the supply as selected
    }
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

// Remove a supply row and remove the supply from selectedSupplyIds array
$(document).on('click', '.removeRowBtn', function () {
    var $row = $(this).closest('.supply-row');
    var supplyId = $row.find('select[name="supplyName[]"]').val();

    // Remove the supply ID from selectedSupplyIds array when a row is removed
    if (supplyId && selectedSupplyIds.includes(supplyId)) {
        selectedSupplyIds = selectedSupplyIds.filter(function (id) {
            return id !== supplyId;
        });
    }

    $row.remove();
});

// When modal shows
$('#forChargingModal').on('show.bs.modal', function () {
    $("#supplyRowsContainer").empty(); // Clear old rows
    addSupplyRow(); // Add one row initially
    loadMedicalSupplies(); // Load supplies

});

// When "Add Supply" button is clicked
$(document).on('click', '#addSupplyBtn', function () {
    addSupplyRow();
});

// Initialize medical supplies
$(document).ready(function () {
    loadMedicalSupplies();
});

function saveSuppliesForOPDPatient() {
    var suppliesMap = new Map();
    var stockIssue = false;

    $('#supplyRowsContainer .supply-row').each(function () {
        var $row = $(this);
        var supplyId = $row.find('select[name="supplyName[]"]').val();
        var qtyUsed = parseInt($row.find('input[name="qtyUsed[]"]').val());
        var qtyAvailable = parseInt($row.find('input[name="qtyAvailable[]"]').val());

        if (!supplyId) {
            alert("Please select a supply.");
            stockIssue = true;
            return false; // Break loop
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

        // ✅ Combine duplicate supplies by summing their quantities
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

    if (suppliesMap.size === 0) {
        alert('Please add at least one supply.');
        return;
    }

    var supplies = Array.from(suppliesMap.entries()).map(([supplyId, qty]) => ({
        SupplyID: supplyId,
        SupplyQty: qty
    }));

    var dataToSend = {
        CaseID: caseId,
        Supplies: supplies
    };

    $.ajax({
        url: '/Outpatients/SaveSupplies',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(dataToSend),
        success: function (response) {
            if (response.success) {
                alert('Supplies saved successfully!');
                $('#forChargingModal').modal('hide');
                $("#supplyUsageForm")[0].reset();
                loadMedicalSupplies(); // Refresh medical supplies list
                loadOutPatientsPartial(); // Refresh Outpatients list
                loadOutPatientRecentSupplies(caseId);
            } else {
                alert(response.message);
            }
        },
        error: function () {
            alert('Failed to save supplies.');
        }
    });
}
