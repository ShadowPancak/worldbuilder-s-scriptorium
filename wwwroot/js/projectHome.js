const params = new URLSearchParams(window.location.search);

const projectId = params.get("id");

const projectTitle = document.getElementById("project-title");
const projectOverview = document.getElementById("project-overview");

loadContent();

async function getProject() {
    let project = "";

    const response = await fetch(`/api/projects/${projectId}`);

    if (response.ok)
        project = await response.json();
    else {
        const error = response.error;
        console.error("Failed to load groups:", error);
    }
    return project;
}

async function loadContent() {
    const project = await getProject();
    projectTitle.textContent = project.projectName;
    projectOverview.textContent = project.description;

    let groups = [];

    const groupsResponse = await fetch(`/api/projects/${projectId}/groups`);

    if (groupsResponse.ok)
        groups = await groupsResponse.json();
    else {
        const error = groupsResponse.error;
        console.error("Failed to load groups:", error);
    }

    let notes = [];

    const notesResponse = await fetch(`/api/projects/${projectId}/notes`);

    if (notesResponse.ok)
        notes = await notesResponse.json();
    else {
        const error = notesResponse.error;
        console.error("Failed to load notes:", error);
    }

    const pagesList = document.getElementById("pages-list");
    const notesList = document.getElementById("notes-list");

    pagesList.replaceChildren();
    notesList.replaceChildren();

    groups.forEach(group => {
        const groupDepth = getGroupDepth(group, groups);

        const item = document.createElement("li");
        item.dataset.groupId = group.id;
        item.classList.add("list-group");
        item.style.setProperty("--depth", groupDepth);

        const groupName = document.createElement("a");
        groupName.textContent = group.groupName;

        groupName.classList.add("group-name");

        item.appendChild(groupName);

        const editButton = document.createElement("button");
        const addEntryButton = document.createElement("button");

        const buttonRow = document.createElement("div");
        buttonRow.classList.add("list-buttons");

        editButton.classList.add("edit-button");
        editButton.textContent = "e";
        buttonRow.appendChild(editButton);

        addEntryButton.classList.add("create-entry-button");
        addEntryButton.textContent = "+";
        buttonRow.appendChild(addEntryButton);

        item.appendChild(buttonRow);

        pagesList.appendChild(item);
    });

    notes.forEach(note => {
        const item = document.createElement("li");
        item.textContent = note.content;

        notesList.appendChild(item);
    });
}

const pagesList = document.getElementById("pages-list");
pagesList.addEventListener("click", (event) => {
    const button = event.target.closest("button");

    if (!button || !pagesList.contains(button)) return;

    if (button.classList.contains("edit-button")) {
        const targetItem = button.closest("li.list-group");
            
        editGroupName(targetItem);
    }
});

document.getElementById("create-group-button").addEventListener("click", () => {
    addGroup();
});

async function getRootGroup() {
    const response = await fetch(`/api/projects/${projectId}/groups/head`);

    if (!response.ok) {
        console.error("Failed to load project root group:", response.status);
        return null;
    }

    const head = await response.json();

    return head;
}

async function editGroupName(targetGroup) {
    const groupName = targetGroup.querySelector("a.group-name");

    const oldName = groupName.textContent;

    groupName.textContent = "";

    const textField = document.createElement("input");

    textField.type = "text";
    textField.value = oldName;

    targetGroup.insertBefore(textField, targetGroup.firstChild);

    textField.focus();
    textField.select();

    let editing = true;

    async function finishEditing(save = true) {
        if (!editing) return;
        editing = false;

        const newName = textField.value.trim();

        try {
            if (save && newName !== oldName) {
                const response = await fetch(`/api/projects/${projectId}/groups/rename`, {
                    method: "PUT",
                    headers: {
                        "Content-Type": "application/json"
                    },
                    body: JSON.stringify({
                        groupId: targetGroup.dataset.groupId,
                        groupName: newName
                    })
                });
                if (!response.ok)
                    throw new Error(`HTTP ${response.status}`);

                groupName.textContent = newName;
            } else
                groupName = oldName;
        } catch(error) {
            console.error("Failed to rename group:", error);
            groupName.textContent = oldName;
        } finally {
            textField.remove();
            document.removeEventListener("click", handleOutsideClick);
        }
    }

    function handleOutsideClick(event) {
        if (!textField.contains(event.target)) {
            finishEditing();
        }
    }

    setTimeout(() => {
        if (editing) {
            document.addEventListener("click", handleOutsideClick)
        }
    }, 0);

    textField.addEventListener("keydown", (event) => {
        if (event.key === "Enter")
            finishEditing();
        else if (event.key === "Escape")
            finishEditing(false);
    });

    textField.addEventListener("click", (event) => {
        event.stopPropagation();
    });
}


async function addGroup() {
    let groupName = "New Group";
    let headGroup = await getRootGroup();
    let headId = headGroup.id;

    const response = await fetch(`/api/projects/${projectId}/groups/add`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
        },
        body: JSON.stringify({
            groupName: groupName,
            parentGroupId: headId
        })
    });

    if (response.ok)
        await loadContent();
    else {
        const error = response.error;
        console.error("Failed to add group:", response.status, error);
    }
}

function getGroupDepth(group, groups) {
    let depth = 0;
    let parentId = group.parentGroupId;

    while (parentId != null) {
        const parent = groups.find(g => g.id === parentId)

        if (!parent)
            break;

        depth++;
        parentId = parent.parentGroupId;
    }
    return depth;
}