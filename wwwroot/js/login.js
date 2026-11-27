const loginForm = document.getElementById("login-form");


const usernameField = document.getElementById("username-field");
const passwordField = document.getElementById("password-field");

loginForm.addEventListener("submit", async (event) => {

    event.preventDefault();

    const username = usernameField.value.trim();
    const password = passwordField.value.trim();

    try {
        const response = await fetch("/api/auth/login", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
            },
            body: JSON.stringify({
                username,
                password,
            })
        });
        if (response.ok) {
            const result = await response.json();

            message = document.getElementById("message");

            message.textContent = "Login successful!";
            message.classList.remove("message-failure");
            message.classList.add("message-success");
            loginForm.reset();
            window.location.href = "/";
        } else if (response.status === 401) {
            message.textContent = "Invalid username or password.";
        } else {
            message.textContent = "Login failed. Please try again.";
        }
    }
    catch (error) {
        console.error("Login error:", error);
        message = document.getElementById("message");
        message.textContent = "Unable to connect to the server.";
    }
});