import { useRef, useState } from "react";

// Verwijderknop met een bevestigingsvenster (<dialog>).
// showModal() houdt de focus in het venster; Escape sluit het venster.
export default function VerwijderKnop({ naam, onBevestig }) {
  const dialogRef = useRef(null);
  const [bezig, setBezig] = useState(false);

  async function bevestig() {
    setBezig(true);
    try {
      await onBevestig();
    } finally {
      setBezig(false);
      dialogRef.current?.close();
    }
  }

  return (
    <>
      <button type="button" className="btn-primary btn-gevaar" onClick={() => dialogRef.current.showModal()}>
        Verwijderen
      </button>

      <dialog ref={dialogRef} className="bevestig-dialog" aria-labelledby="bevestig-titel">
        <h2 id="bevestig-titel">Weet je het zeker?</h2>
        <p>
          Je verwijdert <strong>{naam}</strong>. Dit kan niet ongedaan worden gemaakt.
        </p>
        <div className="knoppenrij">
          <button type="button" className="btn-primary" autoFocus onClick={() => dialogRef.current.close()}>
            Annuleren
          </button>
          <button type="button" className="btn-primary btn-gevaar" onClick={bevestig} disabled={bezig}>
            {bezig ? "Verwijderen…" : "Ja, verwijderen"}
          </button>
        </div>
      </dialog>
    </>
  );
}
