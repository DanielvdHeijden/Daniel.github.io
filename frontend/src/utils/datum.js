// "2026-12-08T00:00:00" -> "8 december 2026"
export function formatDatum(waarde) {
  if (!waarde) return "";
  return new Date(waarde).toLocaleDateString("nl-NL", {
    day: "numeric",
    month: "long",
    year: "numeric",
  });
}

// "2026-12-08T00:00:00" -> "2026-12-08" (de notatie van <input type="date">)
export function naarInvoerDatum(waarde) {
  return waarde ? String(waarde).slice(0, 10) : "";
}

export function vandaag() {
  return new Date().toISOString().slice(0, 10);
}
