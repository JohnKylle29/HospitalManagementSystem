document.addEventListener("DOMContentLoaded", function () {
    document.getElementById("loginForm").addEventListener("submit", function (e) {
        e.preventDefault(); // Prevent normal form submission

        let username = document.getElementById("username").value.trim();
        let password = document.getElementById("password").value.trim();

        if (username === "" || password === "") {
            alert("Please fill in all fields.");
            return;
        }

        fetch("/Login/AuthLogin", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ Username: username, Password: password }),
        })
            .then(response => response.json())
            .then(data => {
                if (data.success) {
                    window.location.href = "/Dashboard"; // Redirect to Dashboard
                } else {
                    alert(data.message); // Show error message
                }
            })
            .catch(error => console.error("Error:", error));
    });
});
