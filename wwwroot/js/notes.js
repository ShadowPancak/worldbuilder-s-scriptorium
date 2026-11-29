loadNotes();

const noteForm = document.getElementById("new-note");
const noteEntry = document.getElementById("new-note-content");
const list = document.getElementById("notes-list");

var projects = [];

AddProjectsToOptions(document.getElementById("note-project"));
AddProjectsToOptions(document.getElementById("project-filter"));

noteForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const newNote = noteEntry.value.trim();
    const noteProject = document.getElementById("note-project");
    let selectedProject = noteProject.value;
    if (selectedProject == "")
        selectedProject = null;

    if (!newNote) return;

    const response = await fetch("/api/notes/add", {
        method: "POST",
        headers: {
            "Content-Type": "application/json"
        },
        body: JSON.stringify({
            content: newNote,
            projectId: selectedProject
        })
    });

    if (response.ok) {
        noteEntry.value = "";
        noteProject.value = "";
        await loadNotes();
    } else {
        const error = await response.json();
        console.error("Failed to create note:", response.status, error);
    }
});

async function loadNotes()
{
    const filter = document.getElementById("filter").value;
    const project = document.getElementById("project-filter").value;

    let request = "";

    switch (filter) {
        case "project":
            request = `/api/projects/${project}/notes`;
            break;
        case "unassigned":
            request = "/api/notes/unassigned";
            break;
        default:
            request = "/api/notes";
            break;
    }

    let notes = [];
   
    const response = await fetch(request);

    if (response.ok)
        notes = await response.json();
    else {
        const error = await response.text();
        console.error("Failed to load notes:", response.status, error);
    }

    list.replaceChildren();
    notes.forEach(note => {
        const item = document.createElement("li");
        item.classList.add("note-group");
        item.dataset.noteId = note.id;

        const text = document.createElement("p");
        text.textContent = note.content;
        item.appendChild(text);

        const projectLink = document.createElement("a");
        if (note.projectId != null) {
            projectLink.href = `/project.html?id=${note.projectId}`;
            projectLink.textContent = note.projectName;
        }
        projectLink.classList.add("project-tag");
        item.appendChild(projectLink);

        const deleteButton = document.createElement("button");
        deleteButton.classList.add("delete-button");
        deleteButton.textContent = "Delete";
        item.appendChild(deleteButton);

        list.appendChild(item);
    });
}

async function deleteNote(noteId)
{
    const response = await fetch(`/api/notes/delete/${noteId}`, {
        method: "DELETE"
    });

    if (response.ok) {
        loadNotes();
    } else {
        console.error("Failed to delete note:", response.status);
    }
}

list.addEventListener("click", (event) => {
    const button = event.target.closest("button.delete-button");
    if (!button || !list.contains(button)) return;

    const targetItem = button.closest("li.note-group");

    const noteId = targetItem.dataset.noteId;

    deleteNote(noteId);
});

async function loadUserProjects() {
    const response = await fetch("/api/projects")

    if (response.ok)
        projects = await response.json();
    else {
        const error = response.text();
        console.error("Failed to load projects:", response.status, error);
    }
}

async function AddProjectsToOptions(optionsField) {
    await loadUserProjects();

    projects.forEach(project => {
        newOption = document.createElement("option");
        newOption.textContent = project.projectName;
        newOption.value = project.id;
        optionsField.appendChild(newOption);
    });
}

const filter = document.getElementById("filter");
const projectFilter = document.getElementById("project-filter")

filter.addEventListener("change", () => {
    projectFilter.classList.toggle("hidden", filter.value != "project");
    loadNotes();
});

projectFilter.addEventListener("change", () => {
    loadNotes();
});