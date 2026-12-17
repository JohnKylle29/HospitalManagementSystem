
// Function to Reload the Users Partial View
function loadUsersPartial() { return HmsWorkspace.refresh("#usersTableContainer", "/Users/Users"); }

// Delete user Function
async function deleteUser(userId, button) {
    const name = button.dataset.recordName || `user #${userId}`;
    if (!await HmsFeedback.confirmAction({ title: 'Delete user?', message: `Delete ${name} from the user list?`, action: 'Delete user', danger: true })) return;
    HmsFeedback.submit(button, {
        url: '/Users/DeleteUser',
        type: 'POST',
        data: { userId: userId },
        success: function (response) {
            HmsFeedback.result(response, 'User deleted.', 'Unable to delete the user.');
            if (response.success) loadUsersPartial();
        },
        error: function () {
            HmsFeedback.notice('Unable to delete the user.');
        }
    });
}

function previewUser(userId) {
    $.ajax({
        url: '/Users/GetUserById',
        type: 'GET',
        data: { userId: userId },
        success: function (response) {
            // Populate the modal fields with the user data
            $("#UfullName").val(response.FullName);
            $("#Uemail").val(response.Email);
            $("#Uusername").val(response.Username);
            $("#Udepartment").val(response.Department);
            $("#Urole").val(response.Role);

            // Ensure the user is set in the modal for the Save button
            $("#UuserId").val(response.UserID); // Set the hidden field value

        },
        error: function () {
            HmsFeedback.notice("An error occurred while fetching user data.");
        }
    });
}

// Edit User Function (Update Record)
function editUser(userId, button) {
    const form = document.getElementById('userForm');
    if (!form.reportValidity()) return;
    var user = {
        UserID: userId, // Add UserID for update functionality
        FullName: $("#UfullName").val(),
        Email: $("#Uemail").val(),
        Username: $("#Uusername").val(),
        Department: $("#Udepartment").val(),
        Role: $("#Urole").val()
    };

    // Perform the AJAX call to save the updated data
    HmsFeedback.submit(button, {
        url: '/Users/EditUser', // Controller URL for saving updated user data
        type: 'POST',
        data: JSON.stringify(user), // Send the user object as a JSON string
        contentType: 'application/json', // Set the content type to JSON
        headers: { RequestVerificationToken: form.elements.__RequestVerificationToken.value },
        success: function (response) {
            if (response.success) {
                HmsFeedback.notice("User record saved.", "success");
                $("#editUserModal").modal('hide'); // Close modal
                form.reset();

                // Reload the Partial View (_Users)
                loadUsersPartial();
            } else if (!HmsFeedback.showFieldErrors(form, response.errors)) {
                HmsFeedback.notice(response.message || 'Unable to save the user record.');
            }
        },
        error: function () {
            HmsFeedback.notice("An error occurred while saving user data.");
        }
    });
}

// Open Access Modal
function accessUser(userId) {
    $.ajax({
        url: '/Users/GetUserAccess',
        type: 'GET',
        data: { id: userId },
        success: function (response) {
            if (response.success) {
                $('#AuserId').val(response.data.UserID);
                $('#AuserFullName').val(response.data.FullName);

                // Set checkboxes based on user access
                $('#accessPatients').prop('checked', response.data.CanAccessPatients);
                $('#accessPharmacy').prop('checked', response.data.CanAccessPharmacy);
                $('#accessBilling').prop('checked', response.data.CanAccessBilling);
                //$('#accessStaff').prop('checked', response.data.CanAccessStaff);
                $('#accessUsers').prop('checked', response.data.CanAccessUsers);

                // Show modal
                $('#accessUserModal').modal('show');
            } else {
                HmsFeedback.notice("Failed to fetch user access details.");
            }
        },
        error: function () {
            HmsFeedback.notice("Error retrieving user access.");
        }
    });
}

// Save User Access
function saveUserAccess(button) {
    var userId = $('#AuserId').val();
    var accessData = {
        UserID: userId,
        CanAccessPatients: $('#accessPatients').is(':checked'),
        CanAccessPharmacy: $('#accessPharmacy').is(':checked'),
        CanAccessBilling: $('#accessBilling').is(':checked'),
        //CanAccessStaff: $('#accessStaff').is(':checked'),
        CanAccessUsers: $('#accessUsers').is(':checked')
    };

    HmsFeedback.submit(button, {
        url: '/Users/UpdateUserAccess',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(accessData),
        success: function (response) {
            if (response.success) {
                HmsFeedback.notice("Module access updated.", "success");
                $('#accessUserModal').modal('hide');
            } else {
                HmsFeedback.notice("Failed to update user access.");
            }
        },
        error: function () {
            HmsFeedback.notice("Error updating user access.");
        }
    });
}
