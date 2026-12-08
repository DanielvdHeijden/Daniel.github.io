// Zet een ApiError om in een begrijpelijke zin voor de gebruiker.
export function foutUitleg(error) {
  switch (error?.status) {
    case 0:
      return error.message;
    case 400:
      return "De API heeft de invoer afgekeurd (400). Controleer de gemarkeerde velden.";
    case 401:
      return "Je bent niet ingelogd (401). De API voert deze actie alleen uit als je bent aangemeld. Log in met een Editor- of Admin-account en probeer het opnieuw.";
    case 403:
      return "Geen toestemming (403). Je bent wel ingelogd, maar je rol mag dit niet. Alleen Editor en Admin mogen projecten en blogposts toevoegen, wijzigen of verwijderen.";
    case 404:
      return error.message || "Dit item bestaat niet (meer) (404).";
    case 409:
      return "Dit item is tussendoor door iemand anders gewijzigd of verwijderd (409). Ververs de pagina en probeer het opnieuw.";
    default:
      if (error?.status >= 500) {
        return `Er ging iets mis op de server (${error.status}). Probeer het later opnieuw.`;
      }
      return error?.message || "Er ging iets onbekends mis.";
  }
}

// Bij 401 of 403 klopt de aanmeldstatus in React misschien niet meer
// (cookie verlopen of rol gewijzigd). Dan vragen we die opnieuw op.
export function isRechtenFout(error) {
  return error?.status === 401 || error?.status === 403;
}
