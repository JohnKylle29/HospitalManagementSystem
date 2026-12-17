// Load Partial View when submenu is clicked
function loadInvetoryPartial() { return HmsWorkspace.refresh("#InventoryTableContainer", "/Inventory/Inventory"); }
function formatPrice(priceInput) {
    var value = parseFloat(priceInput.value);
    if (priceInput.validity.valid && Number.isFinite(value)) {
        priceInput.value = value.toFixed(2); // always two decimal places
    }
}

function validateSupply(form, quantityInput) {
    if (!form.reportValidity()) return false;
    const text = quantityInput.value.trim();
    const quantity = Number(text);
    if (!/^[+-]?\d+$/.test(text) || quantity < -2147483648 || quantity > 2147483647) {
        HmsFeedback.field(quantityInput, 'Enter a whole-number quantity, such as 10.', true);
        return false;
    }
    return true;
}

// Save Supply Function
function saveSupply(button) {
    var form = document.getElementById("addSupplyForm");

    if (!validateSupply(form, document.getElementById('supplyQty'))) return;

    var supplyData = {
        SupplyName: $("#supplyName").val(),
        SupplyPrice: $("#supplyPrice").val(),
        SupplyQty: $("#supplyQty").val(),
    };


    HmsFeedback.submit(button, {
        url: '/Inventory/SaveSupply',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(supplyData),
        success: function (response) {
            if (!response.success && response.message === 'Supply name already exists.') {
                HmsFeedback.field(document.getElementById('supplyName'), 'This name is already in Inventory. Edit the existing item to change its price or stock.', true);
                return;
            }
            HmsFeedback.result(response, 'Supply added to Inventory.', 'The supply could not be added. Review the details and try again.');
            if (response.success) {
                $("#addSupplyModal").modal('hide');
                $("#addSupplyForm")[0].reset();

                loadInvetoryPartial();
            }
        },
        error: function () {
            HmsFeedback.notice('The new supply could not be confirmed. Check Inventory before retrying.');
        }
    });
}

// Function to preview supply data in the Edit Modal
function previewSupply(supplyId) {
    $.ajax({
        url: '/Inventory/GetSupplyById',
        type: 'GET',
        data: { id: supplyId },
        success: function (response) {
            if (response.success) {
                const supply = response.data;
                $('#MSupplyId').val(supply.SupplyID);
                $('#editSupplyModal #edit-supplyName').val(supply.SupplyName);
                $('#editSupplyModal #edit-supplyPrice').val(supply.SupplyPrice);
                $('#editSupplyModal #edit-supplyQty').val(supply.SupplyQty);
            } else {
                HmsFeedback.notice("Unable to load the supply.");
            }
        },
        error: function () {
            HmsFeedback.notice("Error retrieving supply data.");
        }
    });
}

// Function to save edited supply data
function editSupply(supplyId, button) {
    const form = document.getElementById('editSupplyForm');
    if (!validateSupply(form, document.getElementById('edit-supplyQty'))) return;
    const updatedSupply = {
        SupplyID: supplyId,
        SupplyName: $('#editSupplyModal #edit-supplyName').val(),
        SupplyPrice: parseFloat($('#editSupplyModal #edit-supplyPrice').val()),
        SupplyQty: parseInt($('#editSupplyModal #edit-supplyQty').val())
    };

    HmsFeedback.submit(button, {
        url: '/Inventory/UpdateSupply',
        type: 'POST',
        data: updatedSupply,
        success: function (response) {
            if (response.success) {
                HmsFeedback.notice('Supply details updated.', 'success');
                $('#editSupplyModal').modal('hide');
                $("#editSupplyForm")[0].reset();
                loadInvetoryPartial();
            } else {
                HmsFeedback.notice('The supply changes could not be saved. Review the details and try again.');
            }
        },
        error: function () {
            HmsFeedback.notice('The update could not be confirmed. Reopen the supply to check its current details.');
        }
    });
}
