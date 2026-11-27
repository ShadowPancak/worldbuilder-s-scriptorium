async function checkLoginStatus() {
    try {
        const response = await fetch("/api/auth/me");

        if (response.ok) {
            const user = await response.json();

            return user;
        }

        return null;
    }
    catch (error) {
        console.error("Error checking login status:", error);
        return null;
    }
}