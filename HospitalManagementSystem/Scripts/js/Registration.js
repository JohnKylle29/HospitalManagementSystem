$(document).ready(function () {
    console.log("jQuery is loaded, and the script is running.");

    $("#registrationForm").submit(function (event) {
        event.preventDefault(); // Prevent default form submission
        console.log("Form submitted.");

        var form = this;
        if (!form.checkValidity()) {
            form.reportValidity();
            return;
        }

        var password = $("#password").val();
        var confirmPassword = $("#confirm-password").val();

        if (password !== confirmPassword) {
            alert("Passwords do not match.");
            return;
        }

        var userData = {
            FullName: $("#fullname").val(),
            Username: $("#username").val(),
            Email: $("#email").val(),
            Password: password,
            Department: $("#department").val()
        };

        console.log("User data being sent:", userData);

        $.ajax({
            url: '/Registration/SaveUser', // Controller endpoint
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify(userData),
            success: function (response) {
                console.log("AJAX success response:", response);
                if (response.success) {
                    alert(response.message);
                    window.location.href = "/Login/Login"; // Redirect to login page
                } else {
                    alert("Error: " + response.message);
                }
            },
            error: function (xhr, status, error) {
                console.error("AJAX error:", xhr.responseText);
                alert("An error occurred: " + xhr.responseText);
            }
        });
    });
});
