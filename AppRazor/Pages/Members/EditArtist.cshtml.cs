using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Services;
using Models.DTO;
using Models.Interfaces;

namespace AppRazor.Pages
{
    public class EditArtistModel : PageModel
    {
        //Just like for WebApi
        readonly IArtistsService _art_service = null;
        readonly ILogger<EditArtistModel> _logger = null;

        //Set by the handlers from the query string, so the page can use them
        public Guid MusicGroupId { get; set; }
        public bool IsNew { get; set; }

        //InputModel (IM) contains ONLY the properties that are bound to the <form> tag
        [BindProperty]
        public ArtistIM ArtistInput { get; set; }

        #region HTTP Requests
        //The handler parameters are bound from the query string, for example /Members/EditArtist?musicGroupId=...&artistId=...
        //No artistId in the query string means that we create a new artist
        public async Task<IActionResult> OnGetAsync(Guid musicGroupId, Guid? artistId)
        {
            if (musicGroupId == Guid.Empty) return BadRequest("musicGroupId is required");

            MusicGroupId = musicGroupId;
            IsNew = !artistId.HasValue;

            if (IsNew)
            {
                ArtistInput = new ArtistIM();
            }
            else
            {
                var artist = await _art_service.ReadArtistAsync(artistId.Value, false);
                ArtistInput = new ArtistIM(artist.Item);
            }

            return Page();
        }

        //The only post handler, so it needs no name and the save button needs no asp-page-handler.
        //The form has no action, so it posts to the same url and the query string follows along.
        public async Task<IActionResult> OnPostAsync(Guid musicGroupId, Guid? artistId)
        {
            if (musicGroupId == Guid.Empty) return BadRequest("musicGroupId is required");

            MusicGroupId = musicGroupId;
            IsNew = !artistId.HasValue;

            if (ArtistInput.BirthDay > DateTime.Today)
            {
                ModelState.AddModelError("ArtistInput.BirthDay", "The birthday cannot be in the future");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (IsNew)
            {
                await _art_service.CreateArtistAsync(ArtistInput.CreateCUdto(MusicGroupId));
            }
            else
            {
                //Read the artist so it can be updated, non-flat to keep its music groups
                var artist = (await _art_service.ReadArtistAsync(artistId.Value, false)).Item;

                artist = ArtistInput.UpdateModel(artist);
                await _art_service.UpdateArtistAsync(new ArtistCUdto(artist));
            }

            return RedirectToPage("/Members/EditGroup", new { id = musicGroupId });
        }
        #endregion

        #region Constructors
        //Inject services just like in WebApi
        public EditArtistModel(IArtistsService art_service, ILogger<EditArtistModel> logger)
        {
            _art_service = art_service;
            _logger = logger;
        }
        #endregion

        #region Input Model
        public class ArtistIM
        {
            [Required(ErrorMessage = "You must provide a first name")]
            public string FirstName { get; set; }

            [Required(ErrorMessage = "You must provide a last name")]
            public string LastName { get; set; }

            //Optional
            [DataType(DataType.Date)]
            public DateTime? BirthDay { get; set; }

            public ArtistIM() { }
            public ArtistIM(IArtist model)
            {
                FirstName = model.FirstName;
                LastName = model.LastName;
                BirthDay = model.BirthDay;
            }

            //to update the model in database
            public IArtist UpdateModel(IArtist model)
            {
                model.FirstName = this.FirstName;
                model.LastName = this.LastName;
                model.BirthDay = this.BirthDay;
                return model;
            }

            //to create a new artist in the database, as a member of the music group
            public ArtistCUdto CreateCUdto(Guid musicGroupId) => new()
            {
                ArtistId = null,
                FirstName = this.FirstName,
                LastName = this.LastName,
                BirthDay = this.BirthDay,
                MusicGroupsId = new List<Guid> { musicGroupId }
            };
        }
        #endregion
    }
}
