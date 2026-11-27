async function updateContentVisibility() {
    const user = await checkLoginStatus();

    const loggedInContent = document.querySelectorAll(".logged-in-content");
    const loggedOutContent = document.querySelectorAll(".logged-out-content");

    loggedInContent.forEach((element) => {
        element.classList.toggle("hidden", !user);
    });

    loggedOutContent.forEach((element) => {
        element.classList.toggle("hidden", !!user);
    });
}

checkLoginStatus();
updateContentVisibility();