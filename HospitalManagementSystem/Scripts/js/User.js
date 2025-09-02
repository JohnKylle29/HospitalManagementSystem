
// Function to Reload the Users Partial View
function loadUsersPartial() {
    $.ajax({
        url: '/Users/Users', // Action that returns the Partial View
        type: 'GET',
        success: function (data) {
            $("#usersTableContainer").html(data); // Replace content
        },
        error: function () {
            alert("Error loading user records.");
        }
    });
}

// Delete user Function
function deleteUser(userId) {
    if (confirm("Are you sure you want to delete this user?")) {
        $.ajax({
            url: '/Users/DeleteUser',
            type: 'POST',
            data: { userId: userId },
            success: function (response) {
                alert(response.message);
                if (response.success) {
                    loadUsersPartial(); // Refresh the page after deletion
                }
            },
            error: function () {
                alert('An error occurred while deleting the user.');
            }
        });
    }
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
            alert("An error occurred while fetching user data.");
        }
    });
}

// Edit User Function (Update Record)
function editUser(userId) {
    var user = {
        UserID: userId, // Add UserID for update functionality
        FullName: $("#UfullName").val(),
        Email: $("#Uemail").val(),
        Username: $("#Uusername").val(),
        Department: $("#Udepartment").val(),
        Role: $("#Urole").val()
    };

    // Perform the AJAX call to save the updated data
    $.ajax({
        url: '/Users/EditUser', // Controller URL for saving updated user data
        type: 'POST',
        data: JSON.stringify(user), // Send the user object as a JSON string
        contentType: 'application/json', // Set the content type to JSON
        success: function (response) {
            if (response.success) {
                alert(response.message); // Success message
                $("#editUserModal").modal('hide'); // Close modal
                $("#userForm")[0].reset(); // Reset form

                // Reload the Partial View (_Users)
                loadUsersPartial();
            } else {
                alert("Error: " + response.message);
            }
        },
        error: function () {
            alert("An error occurred while saving user data.");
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
                $('#accessStaff').prop('checked', response.data.CanAccessStaff);
                $('#accessUsers').prop('checked', response.data.CanAccessUsers);

                // Show modal
                $('#accessUserModal').modal('show');
            } else {
                alert("Failed to fetch user access details.");
            }
        },
        error: function () {
            alert("Error retrieving user access.");
        }
    });
}

// Save User Access
function saveUserAccess() {
    var userId = $('#AuserId').val();
    var accessData = {
        UserID: userId,
        CanAccessPatients: $('#accessPatients').is(':checked'),
        CanAccessPharmacy: $('#accessPharmacy').is(':checked'),
        CanAccessStaff: $('#accessStaff').is(':checked'),
        CanAccessUsers: $('#accessUsers').is(':checked')
    };

    $.ajax({
        url: '/Users/UpdateUserAccess',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(accessData),
        success: function (response) {
            if (response.success) {
                alert("User access updated successfully.");
                $('#accessUserModal').modal('hide');
            } else {
                alert("Failed to update user access.");
            }
        },
        error: function () {
            alert("Error updating user access.");
        }
    });
}
