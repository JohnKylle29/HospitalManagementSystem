// Function to Reload the _Patients Partial View
function loadStaffsPartial() { return HmsWorkspace.refresh("#staffsTableContainer", "/Staff/Staff"); }

// Save Patient Function
function saveStaff(button) {
    var form = document.getElementById("staffForm");

    // Validate built-in HTML validation
    if (!form.reportValidity()) return;

    // Validate dropdowns
    var gender = document.getElementById("gender").value;
    var civilStatus = document.getElementById("civilStatus").value;

    if (gender === "" || civilStatus === "") {
        HmsFeedback.notice("Please select a valid Gender and Civil Status.");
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
    HmsFeedback.submit(button, {
        url: '/Staff/SaveStaff', // Controller URL
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(staffData),
        success: function (response) {
            if (response.success) {
                HmsFeedback.notice("Staff record saved.", "success");
                $("#addStaffModal").modal('hide'); // Close modal
                $("#staffForm")[0].reset(); // Reset form

                // Reload the Partial View (_Patients)
                loadStaffsPartial();
            } else {
                HmsFeedback.notice("Unable to save the staff record.");
            }
        },
        error: function () {
            HmsFeedback.notice("An error occurred while saving the staff."); // Generic error
        }
    });
}

// Function to Reload the _Patients Partial View


async function deleteStaff(staffId, button) {
    const name = button.dataset.recordName || `staff record #${staffId}`;
    if (!await HmsFeedback.confirmAction({ title: 'Delete staff record?', message: `Delete the staff record for ${name}?`, action: 'Delete staff record', danger: true })) return;
    HmsFeedback.submit(button, {
        url: '/Staff/DeleteStaff',
        type: 'POST',
        data: { staffId: staffId },
        success: function (response) {
            HmsFeedback.result(response, 'Staff record deleted.', 'Unable to delete the staff record.');
            if (response.success) loadStaffsPartial();
        },
        error: function () {
            HmsFeedback.notice('Unable to delete the staff record.');
        }
    });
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
            HmsFeedback.notice("An error occurred while fetching staff data.");
        }
    });
}

// Edit Staff Function (Update Record)
function editStaff(staffId, button) {
    const form = document.getElementById('editStaffForm');
    if (!form.reportValidity()) return;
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
    HmsFeedback.submit(button, {
        url: '/Staff/EditStaff', // Controller URL for saving updated patient data
        type: 'POST',
        data: JSON.stringify(staff), // Send the patient object as a JSON string
        contentType: 'application/json', // Set the content type to JSON
        success: function (response) {
            if (response.success) {
                HmsFeedback.notice("Staff record saved.", "success");
                $("#editStaffModal").modal('hide'); // Close modal
                form.reset();

                // Reload the Partial View (_Patients)
                loadStaffsPartial();
            } else {
                HmsFeedback.notice("Unable to save the staff record.");
            }
        },
        error: function () {
            HmsFeedback.notice("An error occurred while saving staff data.");
        }
    });
}
