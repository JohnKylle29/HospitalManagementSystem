// Load Partial View when submenu is clicked
function loadInvetoryPartial() {
    $.ajax({
        url: '/Inventory/Inventory',  // Corrected the URL here to match the action in the controller
        type: 'GET',
        success: function (data) {
            $("#InventoryTableContainer").html(data);  // Fill the container with the returned partial view content
        },
        error: function () {
            alert("Error loading Inventory records.");
        }
    });
}
function formatPrice() {
    var priceInput = document.getElementById('supplyPrice');
    var value = parseFloat(priceInput.value);
    if (!isNaN(value)) {
        priceInput.value = value.toFixed(2); // always two decimal places
    } else {
        priceInput.value = "0.00"; // default if invalid
    }
}

// Save Supply Function
function saveSupply() {
    var form = document.getElementById("addSupplyForm");

    if (!form.checkValidity()) {
        form.reportValidity();
        return;
    }

    var price = $("#supplyPrice").val();
    var supplyqty = $("#supplyQty").val();

    if (!price || !supplyqty) {
        alert("Please provide a valid Price and Quantity for the supply.");
        return;
    }

    var supplyData = {
        SupplyName: $("#supplyName").val(),
        SupplyPrice: $("#supplyPrice").val(),
        SupplyQty: $("#supplyQty").val(),
    };


    //$("#savePatientBtn").prop("disabled", true); // Disable button to prevent duplicate submissions

    $.ajax({
        url: '/Inventory/SaveSupply',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(supplyData),
        success: function (response) {
            alert(response.message);
            if (response.success) {
                $("#addSupplyModal").modal('hide');
                $("#addSupplyForm")[0].reset();
                loadInvetoryPartial();
            }
        },
        error: function (xhr, status, error) {
            console.error("Save Error:", xhr.responseText);
            alert("An error occurred while saving the Inventory.");
        },
        complete: function () {
            //$("#savePatientBtn").prop("disabled", false); // Re-enable button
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
                $('#editSupplyModal #supplyName').val(supply.SupplyName);
                $('#editSupplyModal #supplyPrice').val(supply.SupplyPrice);
                $('#editSupplyModal #supplyQty').val(supply.SupplyQty);
            } else {
                alert(response.message || "Failed to load supply data.");
            }
        },
        error: function () {
            alert("Error retrieving supply data.");
        }
    });
}

// Function to save edited supply data
function editSupply(supplyId) {
    const updatedSupply = {
        SupplyID: supplyId,
        SupplyName: $('#editSupplyModal #supplyName').val(),
        SupplyPrice: parseFloat($('#editSupplyModal #supplyPrice').val()),
        SupplyQty: parseInt($('#editSupplyModal #supplyQty').val())
    };

    $.ajax({
        url: '/Inventory/UpdateSupply',
        type: 'POST',
        data: updatedSupply,
        success: function (response) {
            if (response.success) {
                alert(response.message || "Supply updated successfully!");
                $('#editSupplyModal').modal('hide');
                $("#editSupplyForm")[0].reset();
                loadInvetoryPartial();
            } else {
                alert(response.message || "Failed to update supply.");
            }
        },
        error: function () {
            alert("Error updating supply.");
        }
    });
}
