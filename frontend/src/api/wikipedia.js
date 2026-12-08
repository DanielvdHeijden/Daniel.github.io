// Externe API (Wikipedia) voor de korte beschrijving van mijn favoriete games.
// Staat los van de eigen API, dus zonder cookies.
export async function getGame(pagina, signal) {
  const url =
    "https://en.wikipedia.org/w/api.php" +
    "?action=query&format=json&formatversion=2&origin=*" +
    "&prop=extracts|pageimages&exintro=1&explaintext=1&exsentences=2" +
    "&piprop=thumbnail&pithumbsize=600&pilicense=any&redirects=1" +
    "&titles=" +
    encodeURIComponent(pagina);

  const response = await fetch(url, { signal });
  if (!response.ok) throw new Error("Game kon niet worden geladen.");

  const data = await response.json();
  const page = data.query?.pages?.[0];
  if (!page || page.missing) throw new Error("Game niet gevonden.");
  return page;
}
