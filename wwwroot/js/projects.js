const projectList = document.getElementById("project-list");

loadProjects();

async function loadProjects() {
    let projects = [];

    const response = await fetch("/api/projects");

    if (response.ok)
        projects = await response.json();
    else {
        const error = response.error();
        console.error("Failed to load projects:", response.status, error);
    }

    const newProjectCard = document.getElementById("new-project-card");
    projectList.replaceChildren();
    projectList.appendChild(newProjectCard);
    projects.forEach(project => {
        const projectCard = createProjectCard(project.id, project.projectName, project.description)
        projectCard.dataset.projectId = project.id;

        projectList.appendChild(projectCard);
    });
}

function createProjectCard(projectId, projectName, projectDesc) {
    const newCard = document.createElement("div");
    newCard.classList.add("card");

    const cardBody = document.createElement("div");
    cardBody.classList.add("card-body");

    const cardHeader = document.createElement("h3");
    const cardLink = document.createElement("a");
    const cardContent = document.createElement("p");
    cardLink.textContent = projectName;
    cardLink.href = `/project.html?id=${projectId}`;
    cardContent.textContent = projectDesc;

    cardHeader.append(cardLink);

    cardBody.append(cardHeader);
    cardBody.append(cardContent);

    const copyButton = document.createElement("button");
    copyButton.classList.add("copy-button");
    copyButton.textContent = "Duplicate";
    const deleteButton = document.createElement("button");
    deleteButton.classList.add("delete-button");
    deleteButton.textContent = "Delete";

    const buttonRow = document.createElement("div");
    buttonRow.classList.add("button-row", "card-buttons");
    buttonRow.appendChild(copyButton);
    buttonRow.appendChild(deleteButton);

    newCard.append(cardBody);
    newCard.appendChild(buttonRow);

    return newCard;
}

projectList.addEventListener("click", (event) => {

    const button = event.target.closest("button");

    if (!button || !projectList.contains(button)) return;

    const targetCard = button.closest(".card");
    const projectId = targetCard.dataset.projectId;
    const projectName = targetCard.querySelector("h3").textContent;
    const projectDesc = targetCard.querySelector("p").textContent;

    if (button.classList.contains("copy-button"))
    {
        duplicateProject(projectName, projectDesc);
        return;
    }

    if (button.classList.contains("delete-button"))
        deleteProject(projectId);

    return;
});

async function duplicateProject(oldName, desc) {
    const copyName = oldName + " (copy)";

    try {
        const response = await fetch("/api/projects/new", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                projectName: copyName,
                description: desc
            })
        });

        if (response.ok) {
            loadProjects();
        } else {
            const error = await response.json();
            console.error("Failed to create project:", response.status, error);
        }
    }
    catch (error) {
        console.error("Error creating project:", error);
    }
}

async function deleteProject(projectId) {
    const response = await fetch(`/api/projects/delete/${projectId}`, {
        method: "DELETE"
    });

    if (response.ok) {
        loadProjects();
    } else {
        console.error("Failed to delete project:", response.status);
    }
}