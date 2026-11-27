const signUpForm = document.getElementById("login-form");

const usernameField = document.getElementById("username-field");
const emailField = document.getElementById("email-field");
const passwordField = document.getElementById("password-field");
const receiveEmailsField = document.getElementById("receive-emails");

signUpForm.addEventListener("submit", async (event) => {
    event.preventDefault();

    const username = usernameField.value.trim();
    const email = emailField.value.trim();
    const password = passwordField.value.trim();
    const receiveEmails = receiveEmailsField.checked;

    try {
        const response = await fetch("/api/auth/register", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
            },
            body: JSON.stringify({
                username,
                email,
                password,
                receiveEmails,
            }) 
        });
        const result = await response.json();
        const message = document.getElementById("message");

        if (response.ok) {
            message.textContent = "Account created successfully!";
            message.classList.remove("message-failure");
            message.classList.add("message-success");
            window.location.href = "/";
        } else {
            message.textContent = result.message || "Registration failed.";
            message.classList.remove("message-success");
            message.classList.add("message-failure");
        }
    }
    catch (error) {
        console.error("Registration error:", error);
        document.getElementById("message").textContent = "Unable to connect to the server.";
    }
});