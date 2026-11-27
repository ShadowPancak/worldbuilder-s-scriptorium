const logOutButton = document.getElementById("log-out-button");

logOutButton.addEventListener("click", async () => {
    const response = await fetch("/api/auth/logout", {
        method: "POST",
    });

    if (response.ok) {
        window.location.reload();
    }
});