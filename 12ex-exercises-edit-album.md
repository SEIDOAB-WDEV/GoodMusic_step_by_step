# Exercises: Delete, create and edit albums in the list (the StatusIM pattern)

In `Members/EditGroup` the user edits a music group together with its **Artists** and **Albums** lists. In these exercises you make the **Albums** list fully editable, **inside that page**: delete an album, create an album and edit an album. You do it in three stages, and each stage can be tested on its own:

1. **Delete** an album
2. **Create** an album
3. **Edit** an album

You use the **same, more complex, pattern as the music group itself** (branch `12-edit-list-item`): the page keeps every change in the form, each album knows its own **status** (`StatusIM`), and **nothing is written to the database until the user presses Save** on the group.

For comparison, `12ex-exercises-edit-artist.md` shows a simpler pattern: a separate page that writes to the database at once. Part 0 explains when you need the more complex one.

This exercise is for `AppRazor` only.

## Prerequisites
- You are on branch `12ex-edit-list-item` and you have done **Exercise 1 (AppRazor)** of `12ex-exercises-delete-artist-album.md`. The **Del** buttons work with a modal. In this exercise you **change** how the album **Del** works. The **Del** for artists stays as it is.
- The solution builds (`dotnet build GoodMusic.slnx` gives 0 errors).
- The database is running and has seeded data (use the **Seed** page if the list is empty).
- Run `AppRazor` with `dotnet run --launch-profile http` (`http://localhost:5183`). `dotnet run` does not reload the code: stop it and start it again after you have changed the code.

> **Save writes to the database.** Until you press the **save** icon, nothing is changed in the database, and the **undo** icon throws all your changes away. After **save** the changes are real. Use the **Seed** page with *Clear before seeding* ticked to get the data back.

---

# Part 0: Study the pattern

## Immediate or deferred?

There are two ways to handle changes in a list:

| | **Immediate** | **Deferred** (this exercise) |
|---|---|---|
| Where you have seen it | **Del** of artists and albums (the delete exercise), the artist page (`12ex-exercises-edit-artist.md`) | The music group itself: it is written when you press **save** |
| When the database is changed | At once, when the button is pressed | When the user presses **save** on the group |
| **Undo** | Cannot bring back what was deleted | Throws the changes away, the database was never touched |
| What the page must remember | Nothing | The changes, until **save**: in the form, in hidden inputs |
| Code | Small | A lot more: statuses, hidden inputs, partial validation |

Deferred is more work for you, but the user can try things out and then give up. And the group and its albums are saved together, as one operation.

## The status of a row

In the deferred pattern **every row knows what has happened to it**. That is the `StatusIM` of the row (IM = input model):

| `StatusIM` | Meaning | Becomes | What **Save** does |
|---|---|---|---|
| `Unchanged` | Read from the database, not touched | `Modified` (**Edit**), `Deleted` (**Del**) | Nothing |
| `Inserted` | New, only exists in the form | Removed from the list (**Del**, **Cancel**) | **Create** in the database |
| `Modified` | The user has started to edit it | `Unchanged` (**Cancel**), `Deleted` (**Del**) | **Update** in the database |
| `Deleted` | The user has deleted it | – (**undo** the group to get it back) | **Delete** in the database |

`EditGroup` already does this for the group itself: `StatusIM` is `Inserted` for a new group and `Unchanged` for an existing one, in a hidden input. The enum already exists in the page model. Now every album gets one.

## What you already have in `EditGroup`

Find these in `EditGroup.cshtml.cs` and `EditGroup.cshtml`. You use them again, for the rows of the album list.

| Piece | Where it is | Used in this exercise for |
|---|---|---|
| **Hidden inputs with an explicit `value="@..."`** | The rows of the lists | Keep the list in the form between posts. The explicit `value` is needed: the tag helpers show the *posted* value (from `ModelState`) before the value in the model, but an explicit `value` wins. |
| **`IsValidPartially(out ..., keys)`** | `OnPostSaveAsync` | Validate only some of the fields: the group's, and now the albums that are going to be written. |
| **`ModelState.Clear()`** | `OnPostUndoAsync` | Needed when the page is shown again with *different* values than those that were posted. |
| **Hidden target + `data-seido-selected-item-id`** | **Del** buttons and modals | Tell the handler *which* row was clicked. |
| **Create → read → update** | `OnPostSaveAsync` | Save the group last, after the album changes. |

## Five things that are new, and tricky

**1. One `albumId` for all the row buttons.** The hidden input `albumId` (with `data-seido-selected-item-id-target`) is already in the page. `select-list-items.js` copies the id of the clicked button into it. You use the **same** mechanism for **Del** (via the modal), **Edit**, **Ok** and **Cancel**. The difference is only the button: in the modal the **Ok** button is not in the row, but a button in the row can post at once:

```razor
<button type="submit" asp-page-handler="EditAlbum" formnovalidate
        data-seido-selected-item-id="@album.AlbumId">Edit</button>
```

The handler is `OnPostEditAlbum(Guid albumId)`. The script copies the id when the button is clicked, and the browser posts after that.

> **`formnovalidate`.** The form is validated by the browser script before it is posted. A button with `formnovalidate` skips that. You need it on **Edit**, **Cancel** and **New album**, otherwise they are blocked while another row has an error.

**2. Find the row by its id, not by its position.** The position `k` in the list is only used to bind the form (`MusicGroupInput.Albums[k].…`). The handler gets an `AlbumId` and looks for the row with it (`First(...)` / `FindIndex(...)`). A new row that is not in the database yet gets `Guid.NewGuid()`. It is only a key in the page, the database makes its own id.

**3. Edit mode.** A row is either shown as text (with hidden inputs) or as text inputs, never both. Two inputs with the same `name` would bind only one of them. The flag `IsEditing` (in a hidden input) tells which one to render.

**4. `ModelState` and positions.** When a row is **removed**, the rows after it get a new position. The tag helpers still look up the posted values by the *old* position, so a text input can show the value of the row that was removed. `ModelState.Clear()` after the change fixes that. It is safe: the model already contains what was posted.

**5. The artists are still deleted at once.** `OnPostDeleteArtistAsync` calls a helper that reads the group from the database again. It also replaced the album list, and that would throw away all the changes in the album list. After this exercise the helper reloads **only the artists**.

## Check yourself

1. Why does a new album get `AlbumId = Guid.NewGuid()` when the database does not use it?
2. What would happen to the changes in the album list if `OnPostDeleteArtistAsync` still reloaded the albums?
3. What is wrong with this row in edit mode?
   ```razor
   <input asp-for="MusicGroupInput.Albums[k].AlbumName" value="@album.AlbumName" type="hidden" />
   <input asp-for="MusicGroupInput.Albums[k].AlbumName" type="text" />
   ```

<details>
<summary>Answers</summary>

1. The page must be able to tell *which* row a button belongs to, before the album exists in the database. The id is the key (the buttons post it as `albumId`). `CreateAlbumAsync` must get `AlbumId = null`, so the DTO is created without it.
2. They would be lost: the list is replaced by what is in the database, so new rows disappear and deleted rows come back.
3. There are two inputs with the same name. The model binder uses the first one, the hidden one, and the text the user typed is lost.
</details>

---

# Stage 1: Delete an album

Today **Del** deletes the album in the database at once. You change it, so it only **marks** the album as `Deleted` in the list. The album is deleted in the database when the group is saved.

Work in `AppRazor/Pages/Members/EditGroup.cshtml.cs` and `EditGroup.cshtml`.

## Step 1.1: The status

In the region *Input Model*:

1. Add `Modified` and `Deleted` to the enum `StatusIM`.
2. Add `public StatusIM StatusIM { get; set; }` to `AlbumIM`, and set it to `StatusIM.Unchanged` in the constructor that takes an `IAlbum`.
3. The comment above `ArtistIM` says that artists and albums are only listed. Change it, the albums are not only listed any more.

<details>
<summary>Solution</summary>

```csharp
public enum StatusIM { Unknown, Unchanged, Inserted, Modified, Deleted }
//Artists are only listed, not editable
public class ArtistIM
{
    ...
}
public class AlbumIM
{
    public StatusIM StatusIM { get; set; }

    public Guid AlbumId { get; set; }
    public string AlbumName { get; set; }
    public int ReleaseYear { get; set; }

    public AlbumIM() { }
    public AlbumIM(IAlbum model)
    {
        StatusIM = StatusIM.Unchanged;
        AlbumId = model.AlbumId;
        AlbumName = model.Name;
        ReleaseYear = model.ReleaseYear;
    }
}
```
</details>

## Step 1.2: The delete handler

Replace `OnPostDeleteAlbumAsync` with a handler that does **not** touch the database:

1. The handler is `OnPostDeleteAlbum(Guid albumId)`. It has no `await`, so it is not `async` and it has no `Async` in the name (the **Ok** button of the modal still posts to `asp-page-handler="DeleteAlbum"`).
2. Find the album in `MusicGroupInput.Albums` by `AlbumId`.
3. Set its `StatusIM` to `StatusIM.Deleted`.
4. `return Page();`

<details>
<summary>Solution</summary>

```csharp
//Albums are NOT deleted in the database here. The album is marked as Deleted in the list
//and is deleted when the music group is saved.
public IActionResult OnPostDeleteAlbum(Guid albumId)
{
    var album = MusicGroupInput.Albums.First(a => a.AlbumId == albumId);
    album.StatusIM = StatusIM.Deleted;

    return Page();
}
```
</details>

## Step 1.3: Reload only the artists

`OnPostDeleteArtistAsync` is not changed, but the helper it calls is. Rename `ReloadListsAsync` to `ReloadArtistsAsync` and let it replace **only** `MusicGroupInput.Artists`. Change the call in `OnPostDeleteArtistAsync`.

<details>
<summary>Solution</summary>

```csharp
#region Reload lists
//Artists are deleted in the database at once. Read them again so the page shows what is left.
//The other fields of MusicGroupInput (name, genre, year) are kept, they may have unsaved edits.
//The albums are NOT reloaded: the album list holds changes that are not saved yet.
private async Task ReloadArtistsAsync()
{
    var mg = await _mg_service.ReadMusicGroupAsync(MusicGroupInput.MusicGroupId, false);
    MusicGroupInput.Artists = mg.Item.Artists?.Select(a => new ArtistIM(a)).ToList() ?? new List<ArtistIM>();
}
#endregion
```

```csharp
public async Task<IActionResult> OnPostDeleteArtistAsync(Guid artistId)
{
    //Delete in the database
    await _art_service.DeleteArtistAsync(artistId);

    await ReloadArtistsAsync();
    return Page();
}
```
</details>

## Step 1.4: Delete in `OnPostSaveAsync`

In `OnPostSaveAsync`, **after** the group has been created (if it is new) and **before** the group is read for the update, delete every album with `StatusIM.Deleted` with `_alb_service.DeleteAlbumAsync`.

> **Why before the group is read?** `new MusicGroupCUdto(mg)` copies the ids of the albums of the group, and `UpdateMusicGroupAsync` looks them all up. If an album was deleted *after* the group was read, the update fails with *"Item id … not existing"*.

<details>
<summary>Solution</summary>

```csharp
//Apply the changes of the album list. This must be done before the music group is read,
//so that the group does not contain albums that are about to be deleted.
foreach (var album in MusicGroupInput.Albums.Where(a => a.StatusIM == StatusIM.Deleted))
{
    await _alb_service.DeleteAlbumAsync(album.AlbumId);
}

//Read the music group so it can be updated
var mg = (await _mg_service.ReadMusicGroupAsync(MusicGroupInput.MusicGroupId, false)).Item;
```
</details>

## Step 1.5: The rows in `EditGroup.cshtml`

In the `@for` loop of the *Albums* section:

1. Add a hidden input for `StatusIM` (with an explicit `value`, like the others).
2. A row that is `Deleted` is shown **struck through** (`text-decoration-line-through text-body-secondary`) and has **no buttons**. The hidden inputs must still be there, so the row is still posted and the group can delete it when it is saved.
3. Other rows are as before.

Refer to the enum from the page as `EditGroupModel.StatusIM.Deleted`.

<details>
<summary>Solution: the rows of the Albums section</summary>

```razor
@for (int k = 0; k < Model.MusicGroupInput.Albums.Count; k++)
{
    <div class="row mb-2 text-center">

        <!-- Hidden fields so the list is preserved by the Modelbinder -->
        <input asp-for="MusicGroupInput.Albums[k].StatusIM" value="@Model.MusicGroupInput.Albums[k].StatusIM" type="hidden" />
        <input asp-for="MusicGroupInput.Albums[k].AlbumId" value="@Model.MusicGroupInput.Albums[k].AlbumId" type="hidden" />
        <input asp-for="MusicGroupInput.Albums[k].AlbumName" value="@Model.MusicGroupInput.Albums[k].AlbumName" type="hidden" />
        <input asp-for="MusicGroupInput.Albums[k].ReleaseYear" value="@Model.MusicGroupInput.Albums[k].ReleaseYear" type="hidden" />

        @if (Model.MusicGroupInput.Albums[k].StatusIM == EditGroupModel.StatusIM.Deleted)
        {
            <!-- Deleted in the list, but not in the database until the group is saved -->
            <div class="col-md-8 themed-grid-col text-decoration-line-through text-body-secondary">@Model.MusicGroupInput.Albums[k].AlbumName</div>
            <div class="col-md-2 themed-grid-col text-decoration-line-through text-body-secondary">@Model.MusicGroupInput.Albums[k].ReleaseYear</div>
            <div class="col-md-2 themed-grid-col"></div>
        }
        else
        {
            <div class="col-md-8 themed-grid-col">@Model.MusicGroupInput.Albums[k].AlbumName</div>
            <div class="col-md-2 themed-grid-col">@Model.MusicGroupInput.Albums[k].ReleaseYear</div>
            <div class="col-md-2 themed-grid-col">
                <!-- Empty button, to be implemented in an exercise -->
                <button class="btn btn-secondary btn-sm m-1" type="button">Edit</button>

                <!-- Button to trigger modal confirmation, the modal is in the form tag below -->
                <button class="btn btn-danger btn-sm m-1" type="button"
                        data-bs-toggle="modal" data-bs-target="#delAlbumModal"
                        data-seido-modal-body="@Model.MusicGroupInput.Albums[k].AlbumName is about to be deleted."
                        data-seido-selected-item-id="@Model.MusicGroupInput.Albums[k].AlbumId">
                    Del
                </button>
            </div>
        }
    </div>
}
```

The modal `delAlbumModal` is not changed.
</details>

## Step 1.6: Test stage 1

Build, restart and use **Test stage 1** below. Then commit:

```
git add -A
git commit -m "AppRazor: deferred delete of albums with StatusIM"
```

---

# Stage 2: Create an album

A **New album** button adds a row at the end of the list, in **edit mode**. The user fills it in and presses **Ok** (the row is validated and leaves edit mode) or **Cancel** (the row is removed). The album is created in the database when the group is saved.

## Step 2.1: The input model

Extend `AlbumIM`:

| Member | Details |
|---|---|
| `bool IsEditing` | `true` while the row is in edit mode |
| `AlbumName` | `[Required(ErrorMessage = "You must provide an album name")]` |
| `ReleaseYear` | `[YearUpToNow(1900)]`, the same attribute that `EstablishedYear` of the group uses |
| `long CopiesSold` | `[Range(0, double.MaxValue, ErrorMessage = "Copies sold must be zero or more")]`. Copy it from the model in the constructor. |
| `CreateCUdto(Guid musicGroupId)` | Returns an `AlbumCUdto`: a new `AlbumCUdto` with `AlbumId = null`, the three properties and `MusicGroupId = musicGroupId` |

> **`Range` with `double`?** `[Range(0, int.MaxValue)]` converts the value to `int` and fails for a large `long`. With `double.MaxValue` the check is done with `double`, which is fine for any `long`.

<details>
<summary>Solution: <code>AlbumIM</code></summary>

```csharp
public class AlbumIM
{
    public StatusIM StatusIM { get; set; }

    //True while the user is editing the album in the list
    public bool IsEditing { get; set; }

    public Guid AlbumId { get; set; }

    [Required(ErrorMessage = "You must provide an album name")]
    public string AlbumName { get; set; }

    [YearUpToNow(1900)]
    public int ReleaseYear { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Copies sold must be zero or more")]
    public long CopiesSold { get; set; }

    public AlbumIM() { }
    public AlbumIM(IAlbum model)
    {
        StatusIM = StatusIM.Unchanged;
        AlbumId = model.AlbumId;
        AlbumName = model.Name;
        ReleaseYear = model.ReleaseYear;
        CopiesSold = model.CopiesSold;
    }

    //to create a new album in the database, as an album of the music group
    public AlbumCUdto CreateCUdto(Guid musicGroupId) => new()
    {
        AlbumId = null,
        Name = this.AlbumName,
        ReleaseYear = this.ReleaseYear,
        CopiesSold = this.CopiesSold,
        MusicGroupId = musicGroupId
    };
}
```
</details>

## Step 2.2: The handlers

Add three handlers and change one. None of them uses the database, so they are not `async`.

**`OnPostAddAlbum()`**: add a new `AlbumIM` at the **end** of `MusicGroupInput.Albums`, with `StatusIM.Inserted`, `IsEditing = true`, `AlbumId = Guid.NewGuid()` and `ReleaseYear = DateTime.Now.Year`.

**`OnPostOkAlbum(Guid albumId)`**: validate **only that album**.
1. Find the position of the album with `FindIndex`.
2. Call `ModelState.IsValidPartially(out ModelValidationResult validationResult, keys)`. The keys are the `ModelState` keys of the three properties: `MusicGroupInput.Albums[idx].AlbumName`, `….ReleaseYear` and `….CopiesSold`. You need the same list in the next step, so put it in a private helper `AlbumKeys(int idx)`.
3. If it is not valid, set `ValidationResult` (the page shows it at the top) and `return Page();`. The row stays in edit mode.
4. Otherwise set `IsEditing = false` on the album and `return Page();`.

**`OnPostCancelAlbum(Guid albumId)`**: in this stage only a new album can be in edit mode, so remove the album from the list. Then call `ModelState.Clear()`.

**`OnPostDeleteAlbum`**: a new album does not exist in the database, so there is nothing to delete later. If the album is `Inserted`, **remove** it from the list and call `ModelState.Clear()`. Otherwise mark it `Deleted` as before.

<details>
<summary>Solution: the handlers</summary>

```csharp
//Albums are NOT deleted in the database here. The album is marked as Deleted in the list
//and is deleted when the music group is saved.
public IActionResult OnPostDeleteAlbum(Guid albumId)
{
    var album = MusicGroupInput.Albums.First(a => a.AlbumId == albumId);

    if (album.StatusIM == StatusIM.Inserted)
    {
        //Not in the database, so just remove it from the list
        MusicGroupInput.Albums.Remove(album);
        ModelState.Clear();
    }
    else
    {
        album.StatusIM = StatusIM.Deleted;
    }

    return Page();
}

public IActionResult OnPostAddAlbum()
{
    //The new album is added in edit mode. Its AlbumId is only used to find it in the list,
    //the database creates its own id.
    MusicGroupInput.Albums.Add(new AlbumIM
    {
        StatusIM = StatusIM.Inserted,
        IsEditing = true,
        AlbumId = Guid.NewGuid(),
        ReleaseYear = DateTime.Now.Year
    });

    return Page();
}

//Ok on an album that is being edited: validate only that album, then leave edit mode
public IActionResult OnPostOkAlbum(Guid albumId)
{
    int idx = MusicGroupInput.Albums.FindIndex(a => a.AlbumId == albumId);

    if (!ModelState.IsValidPartially(out ModelValidationResult validationResult, AlbumKeys(idx)))
    {
        ValidationResult = validationResult;
        return Page();
    }

    MusicGroupInput.Albums[idx].IsEditing = false;
    return Page();
}

//Cancel on an album that is being edited
public IActionResult OnPostCancelAlbum(Guid albumId)
{
    var album = MusicGroupInput.Albums.First(a => a.AlbumId == albumId);

    //An album that was never saved just disappears
    MusicGroupInput.Albums.Remove(album);
    ModelState.Clear();

    return Page();
}
```

The helper, in its own region before `#region Reload lists`:

```csharp
#region Validation keys
//The keys in ModelState of the properties of the album at position idx in the list
private static string[] AlbumKeys(int idx) => new[] {
    $"MusicGroupInput.Albums[{idx}].AlbumName",
    $"MusicGroupInput.Albums[{idx}].ReleaseYear",
    $"MusicGroupInput.Albums[{idx}].CopiesSold" };
#endregion
```
</details>

## Step 2.3: The new albums in `OnPostSaveAsync`

1. **Validate.** The keys that `OnPostSaveAsync` checks are an array of three strings. Make it a `List<string>`, and for every album with `StatusIM.Inserted` add `AlbumKeys(k)` (use a `for` loop, you need the position `k`). Call `IsValidPartially` with `keys.ToArray()`.
2. **Create.** Replace the delete loop with a loop over all albums and a `switch` on `StatusIM`: `Deleted` → `DeleteAlbumAsync`, `Inserted` → `CreateAlbumAsync(album.CreateCUdto(MusicGroupInput.MusicGroupId))`.

> **Why `MusicGroupInput.MusicGroupId` is right for a new group too:** the group is created *before* the albums, and the id of the new group is copied into `MusicGroupInput.MusicGroupId` at once. So an album can be added to a group that does not exist yet when the page opens.

<details>
<summary>Solution: <code>OnPostSaveAsync</code></summary>

```csharp
public async Task<IActionResult> OnPostSaveAsync()
{
    var keys = new List<string> { "MusicGroupInput.Name",
                                  "MusicGroupInput.EstablishedYear",
                                  "MusicGroupInput.Genre" };

    //Also validate the albums that are going to be written to the database
    for (int k = 0; k < MusicGroupInput.Albums.Count; k++)
    {
        if (MusicGroupInput.Albums[k].StatusIM == StatusIM.Inserted)
        {
            keys.AddRange(AlbumKeys(k));
        }
    }

    if (!ModelState.IsValidPartially(out ModelValidationResult validationResult, keys.ToArray()))
    {
        ValidationResult = validationResult;
        return Page();
    }

    //This is where the music plays
    //First, are we creating a new Music group or editing another
    if (MusicGroupInput.StatusIM == StatusIM.Inserted)
    {
        var newMg = await _mg_service.CreateMusicGroupAsync(MusicGroupInput.CreateCUdto());
        //get the newly created MusicGroupId
        MusicGroupInput.MusicGroupId = newMg.Item.MusicGroupId;
    }

    //Apply the changes of the album list. This must be done before the music group is read,
    //so that the group does not contain albums that are about to be deleted.
    foreach (var album in MusicGroupInput.Albums)
    {
        switch (album.StatusIM)
        {
            case StatusIM.Deleted:
                await _alb_service.DeleteAlbumAsync(album.AlbumId);
                break;
            case StatusIM.Inserted:
                await _alb_service.CreateAlbumAsync(album.CreateCUdto(MusicGroupInput.MusicGroupId));
                break;
        }
    }

    //Read the music group so it can be updated
    var mg = (await _mg_service.ReadMusicGroupAsync(MusicGroupInput.MusicGroupId, false)).Item;

    //Update the MusicGroup itself
    mg = MusicGroupInput.UpdateModel(mg);
    await _mg_service.UpdateMusicGroupAsync(new MusicGroupCUdto(mg));

    if (MusicGroupInput.StatusIM == StatusIM.Inserted)
    {
        return RedirectToPage("/ListOfGroups");
    }

    return RedirectToPage("/ViewGroup", new { id = MusicGroupInput.MusicGroupId });
}
```
</details>

## Step 2.4: The Albums section in `EditGroup.cshtml`

Change the section. Now it has four columns: Name (`col-md-5`), Release Year (`col-md-2`), Copies sold (`col-md-2`) and the buttons (`col-md-3`).

1. **Header:** a **New album** button: `type="submit"`, `asp-page-handler="AddAlbum"` and `formnovalidate`.
2. **Hidden inputs in every row:** `StatusIM`, `IsEditing` and `AlbumId`. Always, with an explicit `value`.
3. **A row in edit mode** (`album.IsEditing`) has three **text inputs** with `asp-for` for `AlbumName`, `ReleaseYear` and `CopiesSold`, each with an `asp-validation-for` span. They are *the* bound inputs: no hidden inputs for these three. The buttons are **Ok** (`asp-page-handler="OkAlbum"`) and **Cancel** (`asp-page-handler="CancelAlbum"`, `formnovalidate`). Both are `type="submit"` and have `data-seido-selected-item-id="@album.AlbumId"`.
4. **A row that is not in edit mode** has hidden inputs for the three properties (with `value`), shown as before: struck through if `Deleted`, otherwise with the **Edit** button (still empty) and the **Del** button.

Use a local variable, `var album = Model.MusicGroupInput.Albums[k];`, at the top of the loop. The `asp-for` expressions must still use `Albums[k]`.

<details>
<summary>Solution: the Albums section, up to the modal</summary>

```razor
<div class="row g-1">
    <h3 class="pb-2">
        Albums
        <button class="btn btn-secondary btn-sm m-1" type="submit" asp-page-handler="AddAlbum" formnovalidate>New album</button>
    </h3>

    <!-- This is where the id of the selected album will be stored -->
    <input type="hidden" name="albumId" data-seido-selected-item-id-target />

    <div class="row mb-2 text-center">
        <div class="col-md-5 themed-grid-head-col">Name</div>
        <div class="col-md-2 themed-grid-head-col">Release Year</div>
        <div class="col-md-2 themed-grid-head-col">Copies sold</div>
        <div class="col-md-3 themed-grid-head-col"></div>
    </div>

    @for (int k = 0; k < Model.MusicGroupInput.Albums.Count; k++)
    {
        var album = Model.MusicGroupInput.Albums[k];
        <div class="row mb-2 text-center">

            <!-- Hidden fields so the list is preserved by the Modelbinder -->
            <input asp-for="MusicGroupInput.Albums[k].StatusIM" value="@album.StatusIM" type="hidden" />
            <input asp-for="MusicGroupInput.Albums[k].IsEditing" value="@album.IsEditing" type="hidden" />
            <input asp-for="MusicGroupInput.Albums[k].AlbumId" value="@album.AlbumId" type="hidden" />

            @if (album.IsEditing)
            {
                <!-- Edit mode: these inputs are the ones that are bound, so no hidden fields for them -->
                <div class="col-md-5 themed-grid-col">
                    <input type="text" class="form-control form-control-sm" asp-for="MusicGroupInput.Albums[k].AlbumName" />
                    <span asp-validation-for="MusicGroupInput.Albums[k].AlbumName" class="invalid-feedback"></span>
                </div>
                <div class="col-md-2 themed-grid-col">
                    <input type="text" class="form-control form-control-sm" asp-for="MusicGroupInput.Albums[k].ReleaseYear" />
                    <span asp-validation-for="MusicGroupInput.Albums[k].ReleaseYear" class="invalid-feedback"></span>
                </div>
                <div class="col-md-2 themed-grid-col">
                    <input type="text" class="form-control form-control-sm" asp-for="MusicGroupInput.Albums[k].CopiesSold" />
                    <span asp-validation-for="MusicGroupInput.Albums[k].CopiesSold" class="invalid-feedback"></span>
                </div>
                <div class="col-md-3 themed-grid-col">
                    <button class="btn btn-primary btn-sm m-1" type="submit" asp-page-handler="OkAlbum"
                            data-seido-selected-item-id="@album.AlbumId">
                        Ok
                    </button>
                    <button class="btn btn-secondary btn-sm m-1" type="submit" asp-page-handler="CancelAlbum" formnovalidate
                            data-seido-selected-item-id="@album.AlbumId">
                        Cancel
                    </button>
                </div>
            }
            else
            {
                <!-- Not in edit mode: hidden fields keep the values -->
                <input asp-for="MusicGroupInput.Albums[k].AlbumName" value="@album.AlbumName" type="hidden" />
                <input asp-for="MusicGroupInput.Albums[k].ReleaseYear" value="@album.ReleaseYear" type="hidden" />
                <input asp-for="MusicGroupInput.Albums[k].CopiesSold" value="@album.CopiesSold" type="hidden" />

                @if (album.StatusIM == EditGroupModel.StatusIM.Deleted)
                {
                    <!-- Deleted in the list, but not in the database until the group is saved -->
                    <div class="col-md-5 themed-grid-col text-decoration-line-through text-body-secondary">@album.AlbumName</div>
                    <div class="col-md-2 themed-grid-col text-decoration-line-through text-body-secondary">@album.ReleaseYear</div>
                    <div class="col-md-2 themed-grid-col text-decoration-line-through text-body-secondary">@album.CopiesSold</div>
                    <div class="col-md-3 themed-grid-col"></div>
                }
                else
                {
                    <div class="col-md-5 themed-grid-col">@album.AlbumName</div>
                    <div class="col-md-2 themed-grid-col">@album.ReleaseYear</div>
                    <div class="col-md-2 themed-grid-col">@album.CopiesSold</div>
                    <div class="col-md-3 themed-grid-col">
                        <!-- Empty button, to be implemented in an exercise -->
                        <button class="btn btn-secondary btn-sm m-1" type="button">Edit</button>

                        <!-- Button to trigger modal confirmation, the modal is in the form tag below -->
                        <button class="btn btn-danger btn-sm m-1" type="button"
                                data-bs-toggle="modal" data-bs-target="#delAlbumModal"
                                data-seido-modal-body="@album.AlbumName is about to be deleted."
                                data-seido-selected-item-id="@album.AlbumId">
                            Del
                        </button>
                    </div>
                }
            }
        </div>
    }

    <!-- The modal delAlbumModal is below, not changed -->
```

Errors from `IsValidPartially` are shown by the block at the top of the page (`Model.ValidationResult`). It is already there.
</details>

## Step 2.5: Show that a row is new

It helps the user (and you when you test) to see the status. In the not-deleted, not-editing row, show a small green badge after the album name when the album is `Inserted`:

```razor
<div class="col-md-5 themed-grid-col">
    @album.AlbumName
    @if (album.StatusIM == EditGroupModel.StatusIM.Inserted)
    {
        <span class="badge text-bg-success">new</span>
    }
</div>
```

## Step 2.6: Test stage 2

Build, restart and use **Test stage 2** below. Then commit:

```
git add -A
git commit -m "AppRazor: create albums in the list with StatusIM"
```

---

# Stage 3: Edit an album

The **Edit** button switches the row to edit mode, with the same inputs, **Ok** and **Cancel** as a new album. **Cancel** puts the row back as it is in the database. The change is written when the group is saved.

## Step 3.1: The handler for Edit

Add `OnPostEditAlbum(Guid albumId)`:
1. Find the album by `AlbumId`.
2. Set `IsEditing = true`.
3. If its status is `Unchanged`, set it to `Modified`. (An `Inserted` album stays `Inserted`: it is still created, not updated.)
4. `return Page();`

> **Why is the album `Modified` already when the user presses Edit?** The input fields are bound to the model. If the user types a new value and presses the group's **save** icon without pressing **Ok**, the change should not be lost. A `Modified` album is always updated by **Save**. An update with the same values does no harm. **Cancel** sets the status back.

<details>
<summary>Solution</summary>

```csharp
//Edit on an album: switch the row to edit mode. An album that is not changed yet is now Modified.
public IActionResult OnPostEditAlbum(Guid albumId)
{
    var album = MusicGroupInput.Albums.First(a => a.AlbumId == albumId);

    album.IsEditing = true;
    if (album.StatusIM == StatusIM.Unchanged)
    {
        album.StatusIM = StatusIM.Modified;
    }

    return Page();
}
```
</details>

## Step 3.2: Cancel for a saved album

A saved album has an original in the database. Cancel must show it again.

**Replace** `OnPostCancelAlbum` with `OnPostCancelAlbumAsync` (it uses the database now). **Do not keep both**: two handlers for `CancelAlbum` give an `AmbiguousMatchException`.

1. Find the **position** `idx` of the album with `FindIndex`.
2. If the album is `Inserted`, remove it with `RemoveAt(idx)`.
3. Otherwise read the album with `_alb_service.ReadAlbumAsync(albumId, true)` and replace the row: `MusicGroupInput.Albums[idx] = new AlbumIM(album.Item);`. The constructor sets `Unchanged`, and `IsEditing` is `false`.
4. `ModelState.Clear()`, then `return Page();`. This time the clear is essential: the row is shown with values that are **not** the ones that were posted.

<details>
<summary>Solution</summary>

```csharp
//Cancel on an album that is being edited
public async Task<IActionResult> OnPostCancelAlbumAsync(Guid albumId)
{
    int idx = MusicGroupInput.Albums.FindIndex(a => a.AlbumId == albumId);

    if (MusicGroupInput.Albums[idx].StatusIM == StatusIM.Inserted)
    {
        //An album that was never saved just disappears
        MusicGroupInput.Albums.RemoveAt(idx);
    }
    else
    {
        //Read the album from the database again and show it as it was saved
        var album = await _alb_service.ReadAlbumAsync(albumId, true);
        MusicGroupInput.Albums[idx] = new AlbumIM(album.Item);
    }

    //The tag helpers show the posted values before the values in the model
    ModelState.Clear();

    return Page();
}
```

Note that **Cancel** brings back the album as it is *in the database*. If the user had pressed **Ok** on an earlier edit of the same album, and then edits it again and cancels, that earlier edit is also thrown away. To keep it you would have to remember the values from before each edit. That is a good exercise, but not part of this one (see *Extra*).

A new album (`Inserted`) that has been through **Ok** and is edited again is removed by **Cancel**, because it has no original in the database.
</details>

## Step 3.3: Update in `OnPostSaveAsync`

1. **Validate** the `Modified` albums too: in the loop that adds `AlbumKeys(k)`, accept `StatusIM.Inserted` **or** `StatusIM.Modified` (`is StatusIM.Inserted or StatusIM.Modified`).
2. Add `UpdateModel` to `AlbumIM`, like the one `MusicGroupIM` has: it copies the three properties **to** an `IAlbum` and returns it.
3. Add `case StatusIM.Modified` to the `switch`: read the album with `ReadAlbumAsync(album.AlbumId, false)`, call `album.UpdateModel(model)`, and send `new AlbumCUdto(model)` to `UpdateAlbumAsync`.

> **Why `flat: false` when reading for the update?** `new AlbumCUdto(model)` reads `model.MusicGroup.MusicGroupId`. With a flat read `MusicGroup` is `null`.

<details>
<summary>Solution</summary>

In `OnPostSaveAsync`:

```csharp
if (MusicGroupInput.Albums[k].StatusIM is StatusIM.Inserted or StatusIM.Modified)
{
    keys.AddRange(AlbumKeys(k));
}
```

```csharp
case StatusIM.Modified:
    //Read the album so it can be updated
    var model = (await _alb_service.ReadAlbumAsync(album.AlbumId, false)).Item;
    model = album.UpdateModel(model);
    await _alb_service.UpdateAlbumAsync(new AlbumCUdto(model));
    break;
```

In `AlbumIM`, before `CreateCUdto`:

```csharp
//to update the model in database
public IAlbum UpdateModel(IAlbum model)
{
    model.Name = this.AlbumName;
    model.ReleaseYear = this.ReleaseYear;
    model.CopiesSold = this.CopiesSold;
    return model;
}
```
</details>

## Step 3.4: The Edit button and the status badge

In `EditGroup.cshtml`, in the row that is not in edit mode and not `Deleted`:

1. Replace the empty **Edit** button with `type="submit"`, `asp-page-handler="EditAlbum"`, `formnovalidate` and `data-seido-selected-item-id="@album.AlbumId"`.
2. Next to the *new* badge, add a yellow badge *changed* for `Modified` albums (`badge text-bg-warning`).

<details>
<summary>Solution</summary>

```razor
<div class="col-md-5 themed-grid-col">
    @album.AlbumName
    @if (album.StatusIM == EditGroupModel.StatusIM.Inserted)
    {
        <span class="badge text-bg-success">new</span>
    }
    else if (album.StatusIM == EditGroupModel.StatusIM.Modified)
    {
        <span class="badge text-bg-warning">changed</span>
    }
</div>
```

```razor
<!-- Edit mode is switched on in the page model, so this button posts -->
<button class="btn btn-secondary btn-sm m-1" type="submit" asp-page-handler="EditAlbum" formnovalidate
        data-seido-selected-item-id="@album.AlbumId">
    Edit
</button>
```
</details>

## Step 3.5: Test stage 3

Build, restart and use **Test stage 3** below, and then the **Test everything together**. Then commit:

```
git add -A
git commit -m "AppRazor: edit albums in the list with StatusIM"
```

---

# Test checklists

For every check that says *"in the database"*, open the detail page of the group (the **View** page) in a second browser tab and reload it. It shows what is saved.

## Test stage 1: delete

1. Open **Famous groups**, and **Edit** a group with at least three albums. Change the **group name**, but do not save.
2. Press **Del** on the second album. The modal names that album. Press **Ok**.
3. The album is **struck through** and has no buttons. The other albums still have their buttons, and **the group name still shows what you typed**.
4. The album is still there *in the database*.
5. Press the **undo** icon. The album is back, normal, and the name is the saved one.
6. Delete two albums, and press the **save** icon. *In the database*, those two are gone and the others are still there.
7. Delete an album (do not save), and then delete an **artist** (Del, Ok). The artist is gone at once, and **the album is still struck through**.
8. Open the edit page of a **new** group (**New** in the list). There are no album rows, and everything works.

## Test stage 2: create

1. Press **New album**. A row appears at the end with empty name, this year, and `0` copies sold, and **Ok** and **Cancel**.
2. Press **Ok** with an empty name. You get an error and the row stays in edit mode. Do the same with the year `1800`, with a text in the year and with `-5` copies sold.
3. Fill in a name, a year and copies, and press **Ok**. The row is text, with the green *new* badge, and **Edit** and **Del**.
4. The album is **not** in the database.
5. Press **New album** again and press **Cancel**. The row is gone, without a modal.
6. Press **New album**, **Ok**, then **Del** and **Ok** in the modal. The row is gone at once. It is **not** struck through, because it never existed in the database.
7. Add **two** new albums. Give the first a name and press **Ok**. Type a name in the second, but do **not** press **Ok**. Now **Del** the first album (modal, **Ok**). The second album is now the only new row, **still in edit mode, with the name you typed**.
8. Press **New album**, leave the name empty, and press the group's **save** icon. You get an error at the top, and **nothing** was saved (check the group name too).
9. Fill in the album and press **save**. *In the database*, the album is there.
10. Create a **new group**: fill in name, genre and year, press **New album**, fill in the album, press **Ok**, and **save**. Open the group in the list. It has the album.

## Test stage 3: edit

1. Press **Edit** on a saved album. The row has the three inputs with the saved values, and **Ok** and **Cancel**.
2. Change the name and press **Cancel**. The row shows the saved name, and **the text you typed is gone**.
3. Press **Edit**, change the name and the copies sold, and press **Ok**. The row shows the new values and the yellow *changed* badge. It is **not** changed in the database.
4. Press **save**. *In the database*, the album has the new values.
5. Press **Edit**, type text in the year, and press **Ok**. You get an error, and the row stays in edit mode.
6. A row in edit mode has no **Del**. Press **Ok** on an edited album, then **Del** (modal, **Ok**): the row is struck through. **Save** deletes it (it is not updated).
7. Press **Edit**, change the name and press the group's **save** icon **without** **Ok**. The change is saved.
8. Press **Edit**, empty the name and press the group's **save** icon. You get an error and nothing is saved.

## Test everything together

Open the edit page of a group, and in **one** go: change the group name, delete one album, add one album, edit one album, delete one artist. Look at the page: everything is as you left it. Press **save**. The detail page shows the new name, the new album, the edited album and not the deleted album. Then do it again, but press **undo** instead of **save**: nothing is changed.

---

# Things that can go wrong

| Symptom | Likely cause |
|---|---|
| *"Sequence contains no matching element"* when you press **Del**, **Edit**, **Ok** or **Cancel** | `albumId` is empty. The button has no `data-seido-selected-item-id`, or the hidden input `albumId` with `data-seido-selected-item-id-target` is missing. |
| **Edit**, **Cancel** or **New album** do nothing when another row has an error | The button has no `formnovalidate`. The browser script stops the post. |
| *"Item id … not existing"* when you save | The group was read **before** the deleted albums were deleted. The album loop must be before `ReadMusicGroupAsync`. |
| After you delete an artist, new albums and deleted albums are gone | `OnPostDeleteArtistAsync` still reloads the albums. It must only reload the artists. |
| After you delete or cancel a new row, another row shows text that you typed in the removed row | `ModelState.Clear()` is missing after the row was removed. |
| After **Cancel** the row still shows what you typed | `ModelState.Clear()` is missing. |
| What you type in a row is lost when you press **Ok** | The row has two inputs with the same name, one of them hidden. In edit mode the text inputs must be the only ones. |
| After **Ok** the row shows the old values | The hidden inputs have no explicit `value="@..."`. |
| *"AmbiguousMatchException"* when you press **Cancel** | Both `OnPostCancelAlbum` and `OnPostCancelAlbumAsync` exist. Remove the first. |
| *"AlbumId must be null when creating a new object"* | `CreateCUdto` copies `AlbumId`. It must be `null`. |
| A new album is saved, but not added to a new group | The album is created before the group, or `MusicGroupInput.MusicGroupId` is still empty. |
| An edited album is saved, but the group says *"Item … not existing"* or `NullReferenceException` in `new AlbumCUdto(model)` | The album was read with `flat: true` before the update. |
| **Cancel** also throws away an earlier edit (after **Ok**) of the same album | See the note in step 3.2. It works as intended. |
| The *new* and *changed* badges are not shown | The badges are in the row that is **not** in edit mode, and only for rows that are not `Deleted`. |

---

# Done when

- [ ] **Del** on an album marks it `Deleted`, shows it struck through, and nothing is changed in the database until **save**.
- [ ] **New album** adds a row in edit mode. **Ok** validates only that row. **Cancel** removes it. **Save** creates the album, also for a new group.
- [ ] **Edit** switches a saved album to edit mode. **Cancel** shows it as saved. **Save** updates it.
- [ ] **Undo** throws away all changes in the album list.
- [ ] Deleting an **artist** still happens at once, and it does not touch the changes in the album list.
- [ ] Invalid albums can not be saved, and the user's input is kept.
- [ ] `dotnet build GoodMusic.slnx` gives 0 errors, and each stage is committed.

---

# Extra

1. **Restore.** A `Deleted` row has no buttons. Add a **Restore** button that sets the status back. To what? (Think about `Inserted` albums, which are never `Deleted`.)
2. **Undo one edit.** Make **Cancel** bring back the values from *before the last edit*, not from the database. What must the page remember, and where?
3. **Artists.** Apply the same pattern to the artists list. Why is it harder? (Hint: an artist can be a member of several groups, and what does *delete* mean then?)
4. **Which pattern?** For which of these would you use the simple pattern (a separate page, written at once), and for which the deferred one: *a user profile*, *an order with order lines*, *the tags of a blog post*?

<details>
<summary>Hints</summary>

1. Restore to `Modified`: a restored album that has been edited and an unedited one are both safe to update. A restored `Unchanged` album would need to know that it was `Unchanged` before.
2. A copy of the values at the moment **Edit** was pressed. It must survive the post, so it goes into hidden inputs (or the session), one more set for every row.
3. Deleting an artist in the group list would mean *remove the artist from this group*, while the delete exercise removes the artist everywhere.
4. A user profile: simple. An order with order lines: deferred, the lines and the order belong together and are saved together. Tags: either, depending on how many you expect.
</details>
