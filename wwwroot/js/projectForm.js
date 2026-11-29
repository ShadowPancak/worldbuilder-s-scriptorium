const projectForm = document.getElementById("project-form");
const nameInput = document.getElementById("project-name");
const descInput = document.getElementById("description");

projectForm.addEventListener("submit", async (event) => {
    event.preventDefault();

    const newName = nameInput.value.trim();
    const newDesc = descInput.value.trim();

    if (!newName) return;
    try {
        const response = await fetch("/api/projects/new", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                projectName: newName,
                description: newDesc
            })
        });

        if (response.ok) {
            window.location.href = "/";
        } else {
            const error = await response.text();
            console.error("Failed to create project:", response.status, error);
        }
    }
    catch (error) {
        console.error("Error creating project:", error);
    }
});