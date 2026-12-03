const params = new URLSearchParams(window.location.search);

const entryId = params.get("id");
const projectId = params.get("projectId");

const entryName = document.getElementById("entry-name");
const entryContent = document.getElementById("entry-content");

let previousName = entryName.textContent;
let previousContent = entryContent.textContent;

let currentName = entryName.textContent;
let currentContent = entryContent.textContent;

loadContent();

async function loadContent() {
    let entry = null;

    const response = await fetch(`/api/projects/${projectId}/entries/${entryId}`);

    if (response.ok)
        entry = await response.json();
    else {
        const error = await response.text();
        console.error("Error loading entry:", error);
        return;
    }

    entryName.textContent = entry.entryName;
    entryContent.textContent = entry.content;
}

const editNameButton = document.getElementById("edit-entry-name-button");

editNameButton.addEventListener("click", async () => {
    if (!entryName.isContentEditable)
        previousName = entryName.textContent;

    entryName.contentEditable = !entryName.isContentEditable;
    entryName.focus();
    editNameButton.textContent = entryName.isContentEditable ? "Finish" : "Edit";
    if (!entryName.isContentEditable) {
        entryName.textContent = entryName.textContent.trim();
        if (entryName.textContent === previousName) return;
        if (entryName.textContent === "") {
            entryName.textContent = previousName;
            return;
        }
        editNameButton.disabled = true;
        await updateEntry(entryId, entryName.textContent, currentContent);
        editNameButton.disabled = false;
    }
    currentName = entryName.textContent;
});

const editContentButton = document.getElementById("edit-entry-content-button");

editContentButton.addEventListener("click", async () => {
    if (!entryContent.isContentEditable)
        previousContent = entryContent.textContent;

    entryContent.contentEditable = !entryContent.isContentEditable;
    entryContent.focus();
    editContentButton.textContent = entryContent.isContentEditable ? "Finish" : "Edit";
    if (!entryContent.isContentEditable) {
        entryContent.textContent = entryContent.textContent.trim();
        if (entryContent.textContent === previousContent) return;
        if (entryContent.textContent === "") {
            entryContent.textContent = previousContent;
            return;
        }
        editContentButton.disabled = true;
        await updateEntry(entryId, currentName, entryContent.textContent);
        currentContent = entryContent.textContent;
        editContentButton.disabled = false;
    }
    currentContent = entryContent.textContent;
});

async function updateEntry(entryId, newName, newContent) {
    try {
        const response = await fetch(`/api/projects/${projectId}/entries/${entryId}/update`, {
            method: "PUT",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                entryName: newName,
                content: newContent
            })
        });
        if (!response.ok) {
            const error = await response.text();
            console.error("Error updating entry name:", error);
            entryName.textContent = previousName;
        }
    } catch (error) {
        console.error("Error updating entry name:", error);
        entryName.textContent = previousName;
    }
}

const deleteEntryButton = document.getElementById("delete-entry");

deleteEntryButton.addEventListener("click", async () => {
    const response = await fetch(
        `/api/projects/${projectId}/entries/delete/${entryId}`,
        {
            method: "DELETE"
        }
    );

    if (response.ok) {
        window.location.href = `project.html?id=${projectId}`;
    } else {
        const error = await response.text();
        console.error("Error deleting entry:", error);
    }
});