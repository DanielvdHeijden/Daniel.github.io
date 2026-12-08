// Invoerveld met label, optionele hint en foutmelding.
// aria-invalid en aria-describedby koppelen de foutmelding aan het veld,
// zodat een schermlezer die voorleest als het veld focus krijgt.
export default function FormVeld({
  id,
  label,
  verplicht = false,
  hint,
  fout,
  als = "input",
  ...invoerProps
}) {
  const hintId = hint ? `${id}-hint` : undefined;
  const foutId = fout ? `${id}-fout` : undefined;
  const beschrijving = [hintId, foutId].filter(Boolean).join(" ") || undefined;
  const Invoer = als; // "input" of "textarea"

  return (
    <div className="form-field">
      <label htmlFor={id}>
        {label} {verplicht && <span>(verplicht)</span>}
      </label>
      {hint && (
        <p id={hintId} className="form-hint">
          {hint}
        </p>
      )}
      <Invoer
        id={id}
        name={id}
        required={verplicht}
        aria-invalid={fout ? true : undefined}
        aria-describedby={beschrijving}
        {...invoerProps}
      />
      {fout && (
        <p id={foutId} className="field-error">
          {fout}
        </p>
      )}
    </div>
  );
}
