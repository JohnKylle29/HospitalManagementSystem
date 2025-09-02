// Function to Reload the _Patients Partial View
function loadStaffsPartial() {
    $.ajax({
        url: '/Staff/Staff', // Action that returns the Partial View
        type: 'GET',
        success: function (data) {
            $("#staffsTableContainer").html(data); // Replace content
        },
        error: function () {
            alert("Error loading patient records.");
        }
    });
}

// Save Patient Function
function saveStaff() {
    var form = document.getElementById("staffForm");

    // Validate built-in HTML validation
    if (!form.checkValidity()) {
        form.reportValidity(); // Show validation prompts in fields
        return; // Stop if invalid
    }

    // Validate dropdowns
    var gender = document.getElementById("gender").value;
    var civilStatus = document.getElementById("civilStatus").value;

    if (gender === "" || civilStatus === "") {
        alert("Please select a valid Gender and Civil Status.");
        return;
    }

    // Collect data from the modal form
    var staffData = {
        FirstName: $("#firstName").val(),
        MiddleName: $("#middleName").val(),
        LastName: $("#lastName").val(),
        BirthDate: $("#dobirth").val(),
        Age: $("#age").val(),
        Gender: $("#gender").val(),
        CivilStatus: $("#civilStatus").val(),
        Address: $("#address").val(),
        Department: $("#department").val()
    };

    // AJAX request to save the staff
    $.ajax({
        url: '/Staff/SaveStaff', // Controller URL
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(staffData),
        success: function (response) {
            if (response.success) {
                alert(response.message); // Success message
                $("#addStaffModal").modal('hide'); // Close modal
                $("#staffForm")[0].reset(); // Reset form

                // Reload the Partial View (_Patients)
                loadStaffsPartial();
            } else {
                alert("Error: " + response.message);
            }
        },
        error: function () {
            alert("An error occurred while saving the staff."); // Generic error
        }
    });
}

// Function to Reload the _Patients Partial View
function loadStaffsPartial() {
    $.ajax({
        url: '/Staff/Staff', // Action that returns the Partial View
        type: 'GET',
        success: function (data) {
            $("#staffsTableContainer").html(data); // Replace content
        },
        error: function () {
            alert("Error loading patient records.");
        }
    });
}

// Delete staff Function
function deleteStaff(staffId) {
    if (confirm("Are you sure you want to delete this staff?")) {
        $.ajax({
            url: '/Staff/DeleteStaff',
            type: 'POST',
            data: { staffId: staffId },
            success: function (response) {
                alert(response.message);
                if (response.success) {
                    loadStaffsPartial(); // Refresh the page after deletion
                }
            },
            error: function () {
                alert('An error occurred while deleting the staff.');
            }
        });
    }
}

function previewStaff(staffId) {
    $.ajax({
        url: '/Staff/GetStaffById',
        type: 'GET',
        data: { staffId: staffId },
        success: function (response) {
            // Populate the modal fields with the staff data
            $("#SfirstName").val(response.FirstName);
            $("#SmiddleName").val(response.MiddleName);
            $("#SlastName").val(response.LastName);

            // Convert the BirthDate from the "/Date(854467200000)/" format to a JavaScript Date object
            if (response.BirthDate) {
                var birthDate = new Date(parseInt(response.BirthDate.replace("/Date(", "").replace(")/", "")));
                $("#Sdobirth").val(birthDate.toISOString().split('T')[0]); // Format Date as yyyy-mm-dd

                // Calculate age based on the Date of Birth
                EditcalculateAge(document.getElementById('Sdobirth'), document.getElementById('Sage'));
            } else {
                $("#Sdobirth").val(''); // If no BirthDate, set it to empty
                $("#Sage").val(''); // Clear age as well
            }

            $("#Sgender").val(response.Gender);
            $("#ScivilStatus").val(response.CivilStatus);
            $("#Saddress").val(response.Address);
            $("#Sdepartment").val(response.Department);

            // Ensure the staff is set in the modal for the Save button
            $("#SstaffId").val(response.StaffID); // Set the hidden field value

        },
        error: function () {
            alert("An error occurred while fetching staff data.");
        }
    });
}

// Edit Staff Function (Update Record)
function editStaff(staffId) {
    var staff = {
        StaffID: staffId, // Add StaffID for update functionality
        FirstName: $("#SfirstName").val(),
        MiddleName: $("#SmiddleName").val(),
        LastName: $("#SlastName").val(),
        BirthDate: $("#Sdobirth").val(),
        Age: $("#Sage").val(),
        Gender: $("#Sgender").val(),
        CivilStatus: $("#ScivilStatus").val(),
        Address: $("#Saddress").val(),
        Department: $("#Sdepartment").val()
    };

    // Perform the AJAX call to save the updated data
    $.ajax({
        url: '/Staff/EditStaff', // Controller URL for saving updated patient data
        type: 'POST',
        data: JSON.stringify(staff), // Send the patient object as a JSON string
        contentType: 'application/json', // Set the content type to JSON
        success: function (response) {
            if (response.success) {
                alert(response.message); // Success message
                $("#editStaffModal").modal('hide'); // Close modal
                $("#staffForm")[0].reset(); // Reset form

                // Reload the Partial View (_Patients)
                loadStaffsPartial();
            } else {
                alert("Error: " + response.message);
            }
        },
        error: function () {
            alert("An error occurred while saving staff data.");
        }
    });
}