const params = new URLSearchParams(window.location.search);

const projectId = params.get("id");

const projectTitle = document.getElementById("project-title");
const projectOverview = document.getElementById("project-overview");

let groups = [];

loadContent();

async function getProject() {
    let project = "";

    const response = await fetch(`/api/projects/${projectId}`);

    if (response.ok)
        project = await response.json();
    else {
        const error = response.text();
        console.error("Failed to load groups:", error);
    }
    return project;
}

async function loadContent() {
    const project = await getProject();
    projectTitle.textContent = project.projectName;
    projectOverview.textContent = project.description;

    groups = [];

    const groupsResponse = await fetch(`/api/projects/${projectId}/groups`);

    if (groupsResponse.ok)
        groups = await groupsResponse.json();
    else {
        const error = await groupsResponse.text();
        console.error("Failed to load groups:", error);
    }

    let notes = [];

    const notesResponse = await fetch(`/api/projects/${projectId}/notes`);

    if (notesResponse.ok)
        notes = await notesResponse.json();
    else {
        const error = await notesResponse.text();
        console.error("Failed to load notes:", error);
    }

    const pagesList = document.getElementById("pages-list");
    const notesList = document.getElementById("notes-list");

    pagesList.replaceChildren();
    notesList.replaceChildren();

    const sortedGroups = sortGroups(groups);

    for (const group of sortedGroups) {
        const groupDepth = getGroupDepth(group, groups);

        const groupEntries = await getGroupEntries(group.id);

        const item = document.createElement("li");
        item.dataset.groupId = group.id;
        item.dataset.parentGroupId = group.parentGroupId;
        if (item.dataset.parentGroupId !== null)
            item.draggable = true;
        item.classList.add("list-group", "draggable");
        item.style.setProperty("--depth", groupDepth);

        const groupName = document.createElement("a");
        groupName.textContent = group.groupName;

        groupName.classList.add("group-name");

        const editButton = document.createElement("button");
        const addEntryButton = document.createElement("button");
        const deleteGroupButton = document.createElement("button");

        const buttonRow = document.createElement("div");
        buttonRow.classList.add("list-buttons");

        editButton.classList.add("edit-button");
        editButton.textContent = "e";
        buttonRow.appendChild(editButton);

        addEntryButton.classList.add("create-entry-button");
        addEntryButton.textContent = "+";
        buttonRow.appendChild(addEntryButton);

        if (group.parentGroupId !== null) {
            deleteGroupButton.classList.add("delete-group-button");
            deleteGroupButton.textContent = "-";
            buttonRow.appendChild(deleteGroupButton);
        }

        const entryList = document.createElement("ul");
        entryList.classList.add("entry-list");

        groupEntries.forEach(entry => {
            const entryItem = document.createElement("li");
            const entryLink = document.createElement("a");
            entryLink.href = `/entry.html?id=${entry.id}&projectId=${projectId}`;
            entryLink.textContent = entry.entryName;
            entryItem.dataset.entryId = entry.id;
            entryItem.appendChild(entryLink);
            entryList.appendChild(entryItem);
        });

        const groupHeader = document.createElement("div");
        groupHeader.classList.add("group-header");

        groupHeader.appendChild(groupName);
        groupHeader.appendChild(buttonRow);

        item.appendChild(groupHeader);
        item.appendChild(entryList);

        pagesList.appendChild(item);
    }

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
    } else if (button.classList.contains("create-entry-button")) {
        const target = button.closest("li.list-group");

        addEntry(target.dataset.groupId);
    } else if (button.classList.contains("delete-group-button")) {
        const targetGroup = button.closest(".list-group");

        deleteGroup(targetGroup.dataset.groupId);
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
                groupName.textContent = oldName;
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
        const error = response.text();
        console.error("Failed to add group:", response.status, error);
    }
}

async function deleteGroup(groupId) {
    const response = await fetch(`/api/projects/${projectId}/groups/delete/${groupId}`, {
        method: "DELETE"
    });
    
    if (response.ok)
        loadContent();
    else
        console.error("Failed to delete group:", response.status);
}

let draggedGroupId = null;

const list = document.getElementById("pages-list")

list.addEventListener("dragstart", (event) => {
    const group = event.target.closest("li.list-group");

    if (!group) return;

    if (group.dataset.parentGroupId === null) {
        event.preventDefault();
        return;
    }

    draggedGroupId = group.dataset.groupId;

    event.dataTransfer.effectAllowed = "move";
    event.dataTransfer.setData("text/plain", draggedGroupId);

    group.classList.add("dragging");
});

list.addEventListener("dragover", (event) => {
    const targetGroup = event.target.closest("li.list-group");

    if (!targetGroup || !list.contains(targetGroup)) return;

    const targetId = targetGroup.dataset.groupId;

    if (!canMoveGroup(draggedGroupId, targetId)) return;

    event.preventDefault();
    event.dataTransfer.dropEffect = "move";

    targetGroup.classList.add("drop-over");
});

list.addEventListener("dragleave", (event) => {
    const targetGroup = event.target.closest("li.list-group");

    if (targetGroup && !targetGroup.contains(event.relatedTarget)) {
        targetGroup.classList.remove("drag-over");
    }
});

list.addEventListener("drop", async (event) => {
    event.preventDefault();

    const targetGroup = event.target.closest("li.list-group");

    if (!targetGroup || !pagesList.contains(targetGroup)) return;

    const newParentId = targetGroup.dataset.groupId;

    targetGroup.classList.remove("drag-over");

    if (!canMoveGroup(draggedGroupId, newParentId)) return;

    await moveGroup(draggedGroupId, newParentId);
});

list.addEventListener("dragend", (event) => {
    draggedGroupId = null;

    document.querySelectorAll(".dragging, .drag-over").forEach(element => {
        element.classList.remove("dragging", "drag-over");
    });
});

async function moveGroup(groupId, newParentId) {
    try {
        const response = await fetch(`api/projects/${projectId}/groups/set`, {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                groupId: groupId,
                newParentId: newParentId
            })
        });

        if (!response.ok)
            throw new Error(`HTTP ${response.status}`);

        await loadContent();
    } catch(error) {
        console.error("Failed to move group:", error);
    }
}

function canMoveGroup(groupId, newParentId) {
    if (!groupId || !newParentId) return false;

    if (groupId == newParentId) return false;

    const descendants = getDescendants(groupId);

    if (descendants.includes(newParentId)) return false;

    return true;
}

function getDescendants(groupId) {
    const children = groups.filter(g => g.parentGroupId === groupId);

    let descendants = [];

    for (const child of children) {
        descendants.push(child.id);
        descendants.push(...getDescendants(child.id));
    }

    return descendants;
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

function sortGroups(groups) {
    const sortedGroups = [];

    const root = groups.find(group => group.parentGroupId === null);

    if (!root) return sortedGroups;

    function addChildren(parentId) {
        const children = groups.filter(group => group.parentGroupId === parentId);

        for (const child of children) {
            sortedGroups.push(child);
            addChildren(child.id);
        }
    }

    sortedGroups.push(root);
    addChildren(root.id);

    return sortedGroups;
}

async function addEntry(groupId) {
    const response = await fetch(`/api/projects/${projectId}/groups/${groupId}/entries/add`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
        },
        body: JSON.stringify({
            entryName: "New Entry"
        })
    });
    if (response.ok)
        await loadContent();
    else {
        const error = response.text();
        console.error("Failed to add entry:", response.status, error);
    }
}

async function getGroupEntries(groupId) {
    const response = await fetch(`/api/projects/${projectId}/groups/${groupId}/entries`);

    if (response.ok)
        return await response.json();
    else {
        const error = response.text();
        console.error("Failed to load entries:", response.status, error);
        return [];
    }
}