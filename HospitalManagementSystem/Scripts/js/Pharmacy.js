// Load Partial View
function loadPharmacyPartial() {
    $.ajax({
        url: '/Pharmacy/Pharmacy',
        type: 'GET',
        success: function (data) {
            $("#pharmacyTableContainer").html(data);
        },
        error: function () {
            alert("Error loading patient records.");
        }
    });
}

// Preview IPD Patient and Latest Complaint by CaseId
function previewPatientInPharmacy(caseId) {
    if (!caseId) {
        alert("No Case ID provided.");
        return;
    }

    // Set the hidden field value for saving later
    $('#PCaseId').val(caseId);

    $.ajax({
        url: '/Pharmacy/GetPatientByCaseId',
        type: 'GET',
        data: { caseId: caseId },
        success: function (response) {
            if (response) {
                $("#PfirstName").val(response.FirstName || "");
                $("#PmiddleName").val(response.MiddleName || "");
                $("#PlastName").val(response.LastName || "");

                loadPatientSupplyUsed(caseId);

            } else {
                $("#PfirstName").val("");
                $("#PmiddleName").val("");
                $("#PlastName").val("");
            }
        },
        error: function () {
            $("#PfirstName").val("");
            $("#PmiddleName").val("");
            $("#PlastName").val("");
        }
    });
}

function loadPatientSupplyUsed(caseId) {
    $.ajax({
        url: '/Pharmacy/GetPatientSupplyUsed',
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
                const price = parseFloat(supply.Price).toFixed(2);
                const total = (supply.Quantity * price).toFixed(2);

                var item = `

                    <li class="list-group-item d-flex align-items-center px-2 bg-light">
                        <div class="col-3 fw-semibold">${supply.SupplyName}</div>
                        <div class="col-2 text-center fw-semibold">${supply.Quantity}</div>
                        <div class="col-2 text-center text-success fw-bold">₱${price}</div>
                        <div class="col-2 text-center text-primary fw-bold">₱${total}</div>
                        <div class="col-3 text-end text-muted small fw-semibold">${supply.DateSupplied}</div>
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

function saveGivenSupply() {
    var caseId = $('#PCaseId').val(); // Get the hidden input value

    if (!caseId) {
        alert("Case ID is missing.");
        return;
    }

    // Step 1: Check if medicine has already been given
    $.ajax({
        url: '/Pharmacy/CheckIfMedicineGiven',
        type: 'GET',
        data: { caseId: caseId },
        success: function (response) {
            if (response.isGiven) {
                alert("This patient has already been given the medicine.");
            } else {
                // Step 2: Proceed with original request
                $.ajax({
                    url: '/Pharmacy/GaveSupplies',
                    type: 'GET',
                    data: { caseId: caseId },
                    success: function (response) {
                        if (response.success) {
                            alert("Supplies marked as given.");
                            $('#forSupplyUsedListModal').modal('hide'); // Close modal
                        } else {
                            alert("Something went wrong.");
                        }
                    },
                    error: function () {
                        alert("Failed to update supply status.");
                    }
                });
            }
        },
        error: function () {
            alert("Failed to verify medicine status.");
        }
    });
}

//function saveGivenSupply() {
//    var caseId = $('#PCaseId').val(); // Get the hidden input value

//    if (!caseId) {
//        alert("Case ID is missing.");
//        return;
//    }

//    $.ajax({
//        url: '/Pharmacy/GaveSupplies',
//        type: 'GET',
//        data: { caseId: caseId },
//        success: function (response) {
//            if (response.success) {
//                alert("Supplies marked as given.");
//                $('#forSupplyUsedListModal').modal('hide'); // Close modal
//            } else {
//                alert("Something went wrong.");
//            }
//        },
//        error: function () {
//            alert("Failed to update supply status.");
//        }
//    });
//}

