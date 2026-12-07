using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using AppRazor.SeidoHelpers;
using Newtonsoft.Json;
using Services;
using Models.DTO;
using Models.Interfaces;

namespace AppRazor.Pages
{
    public class EditGroupModel : PageModel
    {
        //Just like for WebApi
        readonly IMusicGroupsService _mg_service = null;
        readonly IAlbumsService _alb_service = null;
        readonly IArtistsService _art_service = null;
        readonly ILogger<EditGroupModel> _logger = null;

        //InputModel (IM) is locally declared classes that contains ONLY the properties of the Model
        //that are bound to the <form> tag
        //EVERY property must be bound to an <input> tag in the <form>
        [BindProperty]
        public MusicGroupIM MusicGroupInput { get; set; }

        //I also use BindProperty to keep between several posts, bound to hidden <input> field
        [BindProperty]
        public string PageHeader { get; set; }

        //Used to populate the dropdown select
        //Notice how it will be populate every time the class is instansiated, i.e. before every get and post
        public List<SelectListItem> GenreItems { set; get; } = new List<SelectListItem>().PopulateSelectList<MusicGenre>();

        //For Validation
        public ModelValidationResult ValidationResult { get; set; } = new ModelValidationResult(false, null, null);

        #region HTTP Requests
        public async Task<IActionResult> OnGetAsync(Guid? id)
        {
            if (id.HasValue)
            {
                //Read a music group from 
                var mg = await _mg_service.ReadMusicGroupAsync(id.Value, false);

                //Populate the InputModel from the music group
                MusicGroupInput = new MusicGroupIM(mg.Item);
                PageHeader = "Edit details of a music group";

            }
            else
            {
                //Create an empty music group
                MusicGroupInput = new MusicGroupIM();
                MusicGroupInput.StatusIM = StatusIM.Inserted;
                MusicGroupInput.Genre = null;

                PageHeader = "Create a new a music group";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostDeleteArtistAsync(Guid artistId)
        {
            //Delete in the database
            await _art_service.DeleteArtistAsync(artistId);

            await ReloadArtistsAsync();
            return Page();
        }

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

        public async Task<IActionResult> OnPostUndoAsync()
        {
            //Reload Music group from Database
            var mg = await _mg_service.ReadMusicGroupAsync(MusicGroupInput.MusicGroupId, false);

            //Repopulate the InputModel
            MusicGroupInput = new MusicGroupIM(mg.Item);
            
            //Clear ModelState to ensure the page displays the updated values
            ModelState.Clear();
            
            return Page();
        }

        public async Task<IActionResult> OnPostSaveAsync()
        {
            var keys = new List<string> { "MusicGroupInput.Name",
                                          "MusicGroupInput.EstablishedYear",
                                          "MusicGroupInput.Genre" };

            //Also validate the albums that are going to be written to the database
            for (int k = 0; k < MusicGroupInput.Albums.Count; k++)
            {
                if (MusicGroupInput.Albums[k].StatusIM is StatusIM.Inserted or StatusIM.Modified)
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
                    case StatusIM.Modified:
                        //Read the album so it can be updated
                        var model = (await _alb_service.ReadAlbumAsync(album.AlbumId, false)).Item;
                        model = album.UpdateModel(model);
                        await _alb_service.UpdateAlbumAsync(new AlbumCUdto(model));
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
        #endregion

        #region Validation keys
        //The keys in ModelState of the properties of the album at position idx in the list
        private static string[] AlbumKeys(int idx) => new[] {
            $"MusicGroupInput.Albums[{idx}].AlbumName",
            $"MusicGroupInput.Albums[{idx}].ReleaseYear",
            $"MusicGroupInput.Albums[{idx}].CopiesSold" };
        #endregion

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

        #region Constructors
        //Inject services just like in WebApi
        public EditGroupModel(IMusicGroupsService mg_service, IAlbumsService alb_service,
                              IArtistsService art_service, ILogger<EditGroupModel> logger)
        {
            _mg_service = mg_service;
            _alb_service = alb_service;
            _art_service = art_service;
            _logger = logger;
        }
        #endregion

        #region Input Model
        //InputModel (IM) is locally declared classes that contains ONLY the properties of the Model
        //that are bound to the <form> tag
        //EVERY property must be bound to an <input> tag in the <form>
        //These classes are in center of ModelBinding and Validation
        public enum StatusIM { Unknown, Unchanged, Inserted, Modified, Deleted }
        //Artists and Albums are only listed, not editable
        public class ArtistIM
        {
            public Guid ArtistId { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }

            public ArtistIM() { }
            public ArtistIM(IArtist model)
            {
                ArtistId = model.ArtistId;
                FirstName = model.FirstName;
                LastName = model.LastName;
            }
        }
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

            //to update the model in database
            public IAlbum UpdateModel(IAlbum model)
            {
                model.Name = this.AlbumName;
                model.ReleaseYear = this.ReleaseYear;
                model.CopiesSold = this.CopiesSold;
                return model;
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
        public class MusicGroupIM
        {
            public StatusIM StatusIM { get; set; }

            public Guid MusicGroupId { get; set; }

            [Required(ErrorMessage = "You must provide a group name")]
            public string Name { get; set; }

            [YearUpToNow(1900)]
            public int EstablishedYear { get; set; }

            //Made nullable and required to force user to make an active selection when creating new group
            [Required(ErrorMessage = "You must select a music genre")]
            public MusicGenre? Genre { get; set; }

            public List<AlbumIM> Albums { get; set; } = new List<AlbumIM>();
            public List<ArtistIM> Artists { get; set; } = new List<ArtistIM>();

            public MusicGroupIM() {}
            public MusicGroupIM(IMusicGroup model)
            {
                StatusIM = StatusIM.Unchanged;
                MusicGroupId = model.MusicGroupId;
                Name = model.Name;
                EstablishedYear = model.EstablishedYear;
                Genre = model.Genre;

                Albums = model.Albums?.Select(m => new AlbumIM(m)).ToList();
                Artists = model.Artists?.Select(m => new ArtistIM(m)).ToList();
            }

            //to update the model in database
            public IMusicGroup UpdateModel(IMusicGroup model)
            {
                model.Name = this.Name;
                model.EstablishedYear = this.EstablishedYear;
                model.Genre = this.Genre.Value;
                return model;
            }

            //to create new music group in the database
            public MusicGroupCUdto CreateCUdto () => new (){
                
                MusicGroupId = null,
                Name = this.Name,
                EstablishedYear = this.EstablishedYear,
                Genre = this.Genre.Value
            };
        }
        #endregion
    }
}
