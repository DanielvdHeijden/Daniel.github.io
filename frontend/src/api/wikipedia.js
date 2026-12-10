// Externe API (Wikipedia) voor de korte beschrijving van mijn favoriete games.
// Staat los van de eigen API, dus zonder cookies.
// Eerst de Nederlandse Wikipedia; heeft die geen artikel, dan de Engelse.
const TALEN = ["nl", "en"];

async function haalPagina(taal, pagina, signal) {
  const url =
    `https://${taal}.wikipedia.org/w/api.php` +
    "?action=query&format=json&formatversion=2&origin=*" +
    "&prop=extracts|pageimages&exintro=1&explaintext=1&exsentences=2" +
    "&piprop=thumbnail&pithumbsize=600&pilicense=any&redirects=1" +
    "&titles=" +
    encodeURIComponent(pagina);

  const response = await fetch(url, { signal });
  if (!response.ok) throw new Error("Game kon niet worden geladen.");

  const data = await response.json();
  const page = data.query?.pages?.[0];
  if (!page || page.missing || !page.extract) return null;
  return { ...page, taal };
}

export async function getGame(pagina, signal) {
  for (const taal of TALEN) {
    const page = await haalPagina(taal, pagina, signal);
    if (page) return page;
  }
  throw new Error("Game niet gevonden.");
}
