using Npgsql;
using WorldbuilderScriptorium.Models;
using WorldbuilderScriptorium.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddSingleton<Npgsql.NpgsqlDataSource>(_ => Npgsql.NpgsqlDataSource.Create(connectionString!));
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<NoteService>();
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<GroupService>();
builder.Services.AddScoped<EntryService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "WorldbuilderScriptorium.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapPost("/api/auth/register", async (RegistrationRequest request, UserService users) => {
    if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new { message = "All required fields must be filled out." });
    }

    try {
        var user = await users.CreateUser(request.Username, request.Email, request.Password, request.ReceiveEmails);
        return Results.Created($"/api/users/{user.Id}", new { user.Id, user.Username, user.Email, user.ReceiveEmails });
    }
    catch(Npgsql.PostgresException ex) when (ex.SqlState == "23505")
    {
        return Results.Conflict(new { message = "That username or email is already in use." });
    }
});

app.MapPost("/api/auth/login", async (LoginRequest request, UserService users, HttpContext context) => {
    if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new { message = "All required fields must be filled out." });
    }

    var user = await users.GetUserByUsername(request.Username);
    if (user == null || !users.VerifyPassword(user, request.Password))
    {
        return Results.Unauthorized();
    }

    var claims = new List<System.Security.Claims.Claim>
    {
        new(System.Security.Claims.ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(System.Security.Claims.ClaimTypes.Name, user.Username)
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

    var principal = new System.Security.Claims.ClaimsPrincipal(identity);

    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

    return Results.Ok(new {
        message = "Login successful",
        username = user.Username,
    });
});

app.MapPost("/api/auth/logout", async (HttpContext context) => {
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok(new { message = "Logout successful" });
});

app.MapGet("/api/auth/me", (HttpContext context) => {
    if (context.User.Identity?.IsAuthenticated != true)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(new {
        isLoggedIn = true,
        username = context.User.Identity.Name,
        userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
    });
});

app.MapPost("/api/notes/add", async(CreateNoteRequest request, HttpContext context, ProjectService projects, NoteService notes) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(request.Content))
        return Results.BadRequest(new { message = "Note content cannot be empty."});

    if (request.ProjectId != null && !await projects.UserOwnsProject(request.ProjectId.Value, userId))
        return Results.Unauthorized();

    try {
        var note = await notes.CreateNote(request.Content, userId, request.ProjectId);
        return Results.Created($"/api/notes/{note.Id}", new { note.Id, note.Content, note.UserId, note.ProjectId});
    }
    catch (Exception ex) {
        return Results.Problem(ex.Message);
    }
}).RequireAuthorization();

app.MapGet("/api/notes", async(HttpContext context, NoteService notes) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    var userNotes = await notes.GetNotesByUser(userId);

    return Results.Ok(userNotes);
}).RequireAuthorization();

app.MapGet("/api/notes/unassigned", async(HttpContext context, NoteService notes) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    var userNotes = await notes.GetUnassignedNotesByUser(userId);

    return Results.Ok(userNotes);
}).RequireAuthorization();

app.MapGet("/api/projects/{projectId:long}/notes", async(HttpContext context, ProjectService projects, NoteService notes, long projectId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    var projectNotes = await notes.GetNotesByProject(projectId, userId);

    return Results.Ok(projectNotes);
}).RequireAuthorization();

app.MapDelete("/api/notes/delete/{noteId:long}", async(HttpContext context, NoteService notes, long noteId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    try {
        bool deleted = await notes.DeleteNote(noteId, userId);

        if (!deleted)
            return Results.NotFound();

        return Results.NoContent();
    }
    catch(Exception) {
        return Results.Problem("An error occured while deleting the note.");
    }
}).RequireAuthorization();

app.MapPost("/api/projects/new", async(CreateProjectRequest request, HttpContext context, ProjectService projects) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(request.ProjectName))
        return Results.BadRequest(new { message = "Project name cannot be empty."});

    try {
        var project = await projects.CreateProject(request.ProjectName, request.Description, userId);
        return Results.Created($"/api/projects/{project.Id}", new { project.Id, project.ProjectName, project.UserId, project.Description});
    }
    catch (Exception ex) {
        return Results.Problem(ex.Message);
    }
}).RequireAuthorization();

app.MapGet("/api/projects", async(HttpContext context, ProjectService projects) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    var userProjects = await projects.GetProjectsByUser(userId);

    return Results.Ok(userProjects);
}).RequireAuthorization();

app.MapGet("/api/projects/{projectId:long}", async(HttpContext context, ProjectService projects, long projectId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    var project = await projects.GetProject(projectId, userId);

    return Results.Ok(project);
}).RequireAuthorization();

app.MapDelete("/api/projects/delete/{projectId:long}", async(HttpContext context, ProjectService projects, long projectId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    try {
        bool deleted = await projects.DeleteProject(projectId, userId);

        if (!deleted)
            return Results.NotFound();

        return Results.NoContent();
    } catch(Exception) {
        return Results.Problem("An error occured while deleting the project.");
    }
}).RequireAuthorization();

app.MapPost("/api/projects/{projectId:long}/groups/add", async(CreateGroupRequest request, HttpContext context, ProjectService projects, GroupService groups, long projectId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    try {
        var group = await groups.CreateGroup(request.GroupName, request.ParentGroupId.Value);
        return Results.Created($"/api/projects/{projectId}/groups/{group.Id}", new { group.Id, group.GroupName, group.ParentGroupId, group.ProjectId});
    }
    catch (Exception ex) {
        return Results.Problem(ex.Message);
    }
}).RequireAuthorization();

app.MapGet("/api/projects/{projectId:long}/groups", async(HttpContext context, ProjectService projects, GroupService groups, long projectId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    var projectGroups = await groups.GetProjectGroups(projectId);

    return Results.Ok(projectGroups);
}).RequireAuthorization();

app.MapPost("/api/projects/{projectId:long}/groups/set", async(ReassignGroupRequest request, HttpContext context, ProjectService projects, GroupService groups, long projectId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    try {
        bool moved = await groups.SetParent(request.GroupId, request.NewParentId);

        if (!moved)
            return Results.NotFound();

        return Results.NoContent();
    }
    catch(Exception) {
        return Results.Problem("An error occured while moving the group.");
    }
}).RequireAuthorization();

app.MapDelete("/api/projects/{projectId:long}/groups/delete/{groupId:long}", async(HttpContext context, ProjectService projects, GroupService groups, long projectId, long groupId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();
    
    try {
        bool deleted = await groups.DeleteGroup(groupId, projectId);

        if (!deleted)
            return Results.NotFound();
        
        return Results.NoContent();
    }
    catch(Exception) {
        return Results.Problem("An error occured while deleting the group.");
    }
}).RequireAuthorization();

app.MapPut("/api/projects/{projectId:long}/groups/rename/", async(RenameGroupRequest request, HttpContext context, ProjectService projects, GroupService groups, long projectId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    try {
        bool updated = await groups.RenameGroup(request.GroupId, projectId, request.GroupName);

        if (!updated)
            return Results.NotFound();

        return Results.NoContent();
    }
    catch(Exception) {
        return Results.Problem("An error occured while renaming the group.");
    }
}).RequireAuthorization();

app.MapGet("/api/projects/{projectId:long}/groups/head", async(HttpContext context, ProjectService projects, GroupService groups, long projectId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    Group group = await groups.GetProjectHead(projectId);

    return Results.Ok(group);
}).RequireAuthorization();

app.MapPost("/api/projects/{projectId:long}/groups/{groupId:long}/entries/add", async(CreateEntryRequest request, HttpContext context, ProjectService projects, EntryService entries, long projectId, long groupId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    try {
        var entry = await entries.CreateEntry(request.EntryName, groupId, projectId);
        return Results.Created($"/api/projects/{projectId}/groups/{groupId}/entries/{entry.Id}", new { entry.Id, entry.EntryName, entry.GroupId});
    } catch (Exception ex) {
        return Results.Problem(ex.Message);
    }
}).RequireAuthorization();

app.MapGet("/api/projects/{projectId:long}/groups/{groupId:long}/entries", async(HttpContext context, ProjectService projects, EntryService entries, long projectId, long groupId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    var groupEntries = await entries.GetGroupEntries(groupId, projectId);

    return Results.Ok(groupEntries);
}).RequireAuthorization();

app.MapGet("/api/projects/{projectId:long}/entries/{entryId:long}", async(HttpContext context, ProjectService projects, EntryService entries, long projectId, long entryId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    var entry = await entries.GetEntry(entryId, projectId);

    if (entry == null)
        return Results.NotFound();

    return Results.Ok(entry);
}).RequireAuthorization();

app.MapPut("/api/projects/{projectId:long}/entries/{entryId:long}/update", async(UpdateEntryRequest request, HttpContext context, ProjectService projects, EntryService entries, long projectId, long entryId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();

    try {
        bool updated = await entries.UpdateEntry(entryId, projectId, request.EntryName, request.Content);

        if (!updated)
            return Results.NotFound();

        return Results.NoContent();
    }
    catch(Exception) {
        return Results.Problem("An error occured while updating the entry.");
    }
}).RequireAuthorization();

app.MapDelete("/api/projects/{projectId:long}/entries/delete/{entryId:long}", async(HttpContext context, ProjectService projects, EntryService entries, long projectId, long entryId) => {
    var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    if (!long.TryParse(userIdClaim, out long userId))
        return Results.Unauthorized();

    if (!await projects.UserOwnsProject(projectId, userId))
        return Results.NotFound();
    
    try {
        bool deleted = await entries.DeleteEntry(entryId, projectId);

        if (!deleted)
            return Results.NotFound();
        
        return Results.NoContent();
    }
    catch(Exception ex) {
        Console.WriteLine($"Error deleting entry: {ex.Message}");
        return Results.Problem("An error occured while deleting the entry.");
    }
}).RequireAuthorization();

app.Run();