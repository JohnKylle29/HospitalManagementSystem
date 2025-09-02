// Load Partial View
function loadBillingPartial() {
    $.ajax({
        url: '/Billing/Billing',
        type: 'GET',
        success: function (data) {
            $("#billingTableContainer").html(data);
        },
        error: function () {
            alert("Error loading billing records.");
        }
    });
}

// Preview IPD Patient and Latest Complaint by CaseId
function previewPatientInBilling(caseId) {
    if (!caseId) {
        alert("No Case ID provided.");
        return;
    }

    // Set the hidden field value for saving later
    $('#PCaseId').val(caseId);

    $.ajax({
        url: '/Billing/GetPatientByCaseId',
        type: 'GET',
        data: { caseId: caseId },
        success: function (response) {
            if (response) {
                $("#PfirstName").val(response.FirstName || "");
                $("#PmiddleName").val(response.MiddleName || "");
                $("#PlastName").val(response.LastName || "");

                loadPatientSupplyUsedInBilling(caseId);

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

// Declare globally so savePAID() can access it
var currentGrandTotal = 0;

function loadPatientSupplyUsedInBilling(caseId) {
    $.ajax({
        url: '/Billing/GetPatientSupplyUsed',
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

            currentGrandTotal = 0; // Reset before summing

            supplies.forEach(function (supply) {
                const price = parseFloat(supply.Price).toFixed(2);
                const total = (supply.Quantity * price).toFixed(2);
                currentGrandTotal += parseFloat(total);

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

            var totalRow = `
                <li class="list-group-item d-flex align-items-center px-2 bg-warning-subtle border-top border-dark">
                    <div class="col-3 fw-bold text-dark">TOTAL</div>
                    <div class="col-2"></div>
                    <div class="col-2"></div>
                    <div class="col-2 text-center text-dark fw-bold">₱${currentGrandTotal.toFixed(2)}</div>
                    <div class="col-3"></div>
                </li>
            `;
            console.log("Appending total row: ₱" + currentGrandTotal.toFixed(2));
            $list.append(totalRow);
        },
        error: function () {
            console.log("Error while fetching supply list.");
            $('#recentSupplyList').empty();
            $('#noRecentSupplies').show().text('Error retrieving supplies.');
        }
    });
}

function savePAID() {
    var caseId = $('#PCaseId').val();

    if (!caseId) {
        alert("Case ID is missing.");
        return;
    }

    // Step 0: Check if patient is already marked as paid
    $.ajax({
        url: '/Billing/CheckIfAlreadyPaid',
        type: 'GET',
        data: { caseId: caseId },
        success: function (res) {
            if (res.isPaid) {
                alert("This patient has already been marked as paid.");
                return;
            }

            // Step 1: Check if medicine was given
            $.ajax({
                url: '/Billing/CheckMedicineGivenStatus',
                type: 'GET',
                data: { caseId: caseId },
                success: function (response) {
                    if (!response.success) {
                        alert("Error: " + (response.message || "Unable to verify medicine status."));
                        return;
                    }

                    if (!response.isGiven) {
                        alert("Please confirm with the pharmacist whether the supplies have been given to the patient (CaseID: " + caseId + "), and advise them to click 'DONE' on that record before proceeding with this process.");
                        return;
                    }

                    // Step 2: Proceed with marking as paid
                    $.ajax({
                        url: '/Billing/savePAIDPatient',
                        type: 'GET',
                        data: {
                            caseId: caseId,
                            totalPrice: currentGrandTotal
                        },
                        success: function (response) {
                            if (response.success) {
                                alert("Patient is Paid");
                                $('#forSupplyUsedListModal').modal('hide');
                            } else {
                                alert("Something went wrong: " + (response.message || ""));
                            }
                        },
                        error: function () {
                            alert("Failed to mark the patient as paid.");
                        }
                    });

                },
                error: function () {
                    alert("Failed to validate medicine status.");
                }
            });
        },
        error: function () {
            alert("Failed to verify discharge status.");
        }
    });
}
