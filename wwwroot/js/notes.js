const noteForm = document.getElementById("new-note");
const noteEntry = document.getElementById("new-note-content");
const list = document.getElementById("notes-list");

noteForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const newNote = noteEntry.value.trim();

    if (!newNote) return;

    const response = await fetch("/api/notes/add", {
        method: "POST",
        headers: {
            "Content-Type": "application/json"
        },
        body: JSON.stringify({
            content: newNote,
            projectId: null
        })
    });

    if (response.ok) {
        noteEntry.value = "";
        await loadNotes();
    } else {
        const error = await response.json();
        console.error("Failed to create note:", response.status, error);
    }
});

async function loadNotes()
{
    const notesList = document.getElementById("notes-list");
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
   
    const response = await fetch(request);

    if (response.ok) {
        const notes = await response.json();
        console.log(notes);
    } else {
        const error = await response.text();
        console.error("Failed to load notes:", response.status, error);
    }
}