# Doorstep CO

[![CI](https://github.com/SamuelMarino2108/doorstep-co/actions/workflows/ci.yml/badge.svg)](https://github.com/SamuelMarino2108/doorstep-co/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/DoorstepCO.Core.svg)](https://www.nuget.org/packages/DoorstepCO.Core)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A .NET library and HTTP API that parses, normalizes and validates free-text addresses in Bogotá, Colombia, so bad
addresses are caught before a shipment is dispatched.

```
"cll 59 a bis sur # 80-12 apto 302"  →  "CL 59A BIS SUR 80 12 AP 302"
```

Every address comes back with its structured components, a confidence score and a list of detected issues.
Parsing is deterministic and rule-based: no AI, no external services, no dependencies.

It also assigns the official **locality** of each address, from 1.6 million plates of Bogotá's cadastre.

## Live demo

**[doorstep-co.onrender.com](https://doorstep-co.onrender.com/)**: web UI to normalize one address, find its locality or upload a `.csv`/`.xlsx` file.
To explore and try the API, open **[Swagger UI](https://doorstep-co.onrender.com/swagger)** or use the
*Ver la API* button in the web UI.

> [!NOTE]
> The demo runs on Render's free plan. The instance goes to sleep after 15 minutes without traffic, so the
> first request can take up to a minute while it wakes up. After that, responses are immediate.

## What it understands

| Feature | Examples |
|---|---|
| Road types and their variants | calle, cll, cl, carrera, cra, kr, k, diagonal, dg, transversal, tv, avenida, av, autopista, circular, circunvalar |
| Misspelled road types | `carrerra 7 # 10-20` → `CRA 7 10 20`, flagged `CorrectedTypo` |
| Compound avenues | `avenida calle 26` → `AC 26`, `av. carrera 68` → `AK 68` |
| Named avenues | `av boyacá # 80-12` → `AK 72 80 12` |
| Letters and BIS | `59 a bis`, `68B`, `59-a` |
| Ordinal road numbers | `calle 1ra`, `calle 2da`, `calle primera` |
| Quadrants | `sur` always qualifies the calle and `este` the carrera; `norte` is implicit and dropped |
| Plate separators | `#`, `no.`, `nro`, `numero` |
| Complements | apartamento, torre, interior, bloque, casa, manzana, lote, oficina, local, piso, bodega, consultorio, etapa, sector |
| Named complements | conjunto, edificio, barrio, urbanización: `edificio el roble` → `ED EL ROBLE` |
| Trailing city or department | `cra 7 # 10-20, Bogotá D.C.` → `CRA 7 10 20` |
| Text before the address | `cc el roble calle 59 # 80-12` → `CL 59 80 12 CC EL ROBLE`, flagged `TextBeforeAddress` |
| Complement-only addresses | `mz 4 casa 12` → `MZ 4 CA 12`, flagged as non-standard |
| Rural addresses | vereda, finca, km... flagged as non-standard |

Single `S` and `E` letters after a number are read as Sur and Este, following the nomenclature of Bogotá.
Addresses from other cities and municipalities are out of scope.

## Library

```bash
dotnet add package DoorstepCO.Core
```

```csharp
using DoorstepCO.Core;

var result = AddressValidator.Validate("cll 59 a bis sur # 80-12 apto 302 frente al parque");

result.Normalized;  // "CL 59A BIS SUR 80 12 AP 302 FRENTE AL PARQUE"
result.Confidence;  // 0.7
result.Issues;      // [UnrecognizedText: "frente al parque"]
result.Address;     // RoadType, Road, Cross, PlateNumber, Complements and Remarks
```

`Confidence` goes from 0.0 (unusable) to 1.0 (no issues found). Each issue lowers it:

| Issue | Meaning | Penalty |
|---|---|---|
| `Empty` | The input is blank | 1.0 |
| `Unparseable` | The input is not an urban address | 1.0 |
| `RuralAddress` | Rural keywords such as vereda, finca or km (non-standard) | 0.8 |
| `NonStandardAddress` | No road, only complements, e.g. `mz 4 casa 12` | 0.8 |
| `ZeroNumber` | The road, crossing road or plate number is 0 | 0.4 |
| `UnrecognizedText` | Trailing text was not recognized; it is kept at the end of `Normalized` | 0.3 |
| `TextBeforeAddress` | Text before the address was not recognized; it is kept at the end of `Normalized` | 0.3 |
| `IncompleteComplement` | A complement has no value, e.g. `... apto`; the text is kept at the end of `Normalized` | 0.3 |
| `RoadNumberOutOfRange` | The calle is above 245 or the carrera above 160 (Sur and Este included) | 0.3 |
| `DoubleLetterRoad` | The road or crossing road has two letters, e.g. `calle 44ae`; Bogotá has none | 0.3 |
| `PlateNumberOutOfRange` | The plate number is greater than 250 | 0.3 |
| `JoinedPlateNumber` | The crossing road and the plate number were written together and were split, e.g. `# 8012` read as `# 80-12` | 0.2 |
| `NamedRoad` | The road is a name that could not be matched to its number, e.g. `av jimenez` | 0.2 |
| `CorrectedTypo` | The road type was misspelled and corrected, e.g. `carrerra` | 0.1 |

Plate numbers are written with at least two digits: `calle 10 # 4-5` → `CL 10 4 05`.

## HTTP API

### Run it

With the .NET 8 SDK:

```bash
dotnet run --project src/DoorstepCO.Api
```

The API listens on http://localhost:5132. With Docker:

```bash
docker build --tag doorstep-co-api .
docker run --rm -p 8080:8080 doorstep-co-api
```

The API listens on http://localhost:8080.

| Path | Description |
|---|---|
| `/` | Web UI: find the locality of one address, normalize it, or upload a file |
| `POST /normalize` | Normalize a single address |
| `POST /normalize/batch` | Normalize a `.csv` or `.xlsx` file |
| `POST /localities` | Review the locality of a single address |
| `POST /localities/batch` | Review the localities of a `.csv` or `.xlsx` file |
| `/verified-addresses` | Search and extend the verified addresses (local runs only) |
| `/features` | Which optional features are on |
| `/health` | Health check |
| `/swagger` | Swagger UI to explore and try the API |

### `POST /normalize`

```bash
curl -X POST http://localhost:5132/normalize \
  -H "Content-Type: application/json" \
  -d '{"address": "cll 59 a bis sur # 80-12 apto 302 frente al parque"}'
```

```json
{
  "address": {
    "roadType": "Calle",
    "road": { "number": 59, "letter": "A", "isBis": true, "bisLetter": null, "quadrant": "Sur", "name": null, "secondLetter": null },
    "cross": { "number": 80, "letter": null, "isBis": false, "bisLetter": null, "quadrant": null, "name": null, "secondLetter": null },
    "plateNumber": 12,
    "complements": [{ "type": "Apartamento", "value": "302" }],
    "remarks": "FRENTE AL PARQUE"
  },
  "normalized": "CL 59A BIS SUR 80 12 AP 302 FRENTE AL PARQUE",
  "confidence": 0.7,
  "issues": [
    {
      "code": "UnrecognizedText",
      "message": "Text after the address was not recognized and was kept as remarks. \"frente al parque\"",
      "detail": "frente al parque"
    }
  ]
}
```

When the address cannot be parsed, `address` and `normalized` are `null` and `confidence` is `0`. When it is
made only of complements, `address` is `null` and `normalized` holds the complements (`"MZ 4 CA 12"`).

### `POST /normalize/batch`

Upload a `.csv` or `.xlsx` file (up to 10 MB) as the `file` field of a multipart form. The file needs a
`DIRECCION` column (case and accents are ignored). The response is the same file, named `<name>-normalizada`,
with three columns appended:

| Column | Content |
|---|---|
| `NORMALIZADA` | The normalized address; empty when nothing could be recognized |
| `CONFIANZA` | The confidence score, from `0.00` to `1.00` |
| `PROBLEMAS` | The issues, in Spanish and separated by `; `; empty when there are none |

Rows with a blank address keep the three cells empty. CSV files may be separated by commas, semicolons or tabs.

```bash
curl -F "file=@samples/direcciones.csv" http://localhost:5132/normalize/batch -o direcciones-normalizada.csv
```

```
PEDIDO;DIRECCION;CIUDAD;NORMALIZADA;CONFIANZA;PROBLEMAS
1001;cll 59 a bis sur # 80-12 apto 302;Bogotá;CL 59A BIS SUR 80 12 AP 302;1.00;
1006;cl 10 # 5-51 frente al parque;Bogotá;CL 10 5 51 FRENTE AL PARQUE;0.70;No se reconoce un texto y se dejó al final: «frente al parque».
1007;vereda el salitre finca la esperanza;Bogotá;;0.00;"Parece una dirección rural (vereda, finca, km…) y no sigue la nomenclatura urbana.; No se reconoce como una dirección urbana (tipo de vía, número, cruce y placa)."
1008;cra 15 # 0-45;Bogotá;CRA 15 0 45;0.60;La vía, el cruce o la placa es 0.
1010;mz 4 casa 12;Bogotá;MZ 4 CA 12;0.20;No tiene vía, solo complementos, y no sigue la nomenclatura urbana.
```

Errors are returned as `400 Bad Request` problem details with a `code`: `EmptyFile`, `MissingAddressColumn`,
`AmbiguousAddressColumn`, `MissingLocalityColumn`, `UnreadableFile`, `UnsupportedFileType` or `FileTooLarge`.

### Columns and summary

Both batch endpoints read the `DIRECCION` column. Without it, they read the only one with a similar name, such as
`Dirección destinatario`, `DIR_ENTREGA` or `Domicilio`; columns about the sender, an email or an IP are ignored. When
several fit, or none does, the error lists them in `columns`, and the `addressColumn` form field says which one to
read. The web UI asks for it.

The `X-Batch-Summary` response header holds a JSON summary: the column read, the rows, those with nothing to review,
and how many rows have each alert or issue, with the numbers of the first ten. The web UI shows only the
totals; the file never includes any of it.

### `POST /localities/batch`

Upload a `.csv` or `.xlsx` file with a `DIRECCION` column and, optionally, a `LOCALIDAD` one. The response is the same file, named
`<name>-localidades`, with three columns appended. The original columns never change.

| Column | Content |
|---|---|
| `ARREGLO` | The right locality, only when it differs from the written one. When the address cannot be located, the written one is repeated here, or `BOGOTA` when there is none |
| `ALERTAS` | What to review, one text per row; empty when there is nothing to review |
| `CODIGO POSTAL` | The six-digit postal code of the address, when it is known |

When the file has no `LOCALIDAD` column, the columns appended are `LOCALIDAD`, with the locality found,
`ALERTAS` and `CODIGO POSTAL`.
There is no `ARREGLO`, and what is said below about it applies to `LOCALIDAD`.

When there is no `DIRECCION` or `LOCALIDAD` column, one with a similar name is read (`Dirección destinatario`,
`Localidad destino`). See [Columns and summary](#columns-and-summary).

A blank or unknown `LOCALIDAD`, or `BOGOTA`, means the locality is not known. The locality comes from the first
source that knows the address: the verified addresses, its exact plate, the nearest plate on the same block, or an
estimate from the closest block.

| `ALERTAS` | Meaning |
|---|---|
| `Dirección incompleta` | Blank, unreadable, or without a crossing road or a known crossing; the locality is the written one, or `BOGOTA` |
| `Otro municipio` | The row names another municipality; the locality is `SOACHA`, or `BOGOTA` for any other one |
| `Revisar Sur o Este` | The address seems to lack Sur or Este (its block may only exist with them), or the written locality fits another version of it |
| `Localidad no coincide` | The address text names a locality other than the one of its plate or crossing, which is the one given |
| `Límite de localidad` | The same plate appears in two localities, or a crossing without plate is between them; then the one with more plates is given |
| `Otra localidad` | The written locality was replaced |
| `Placa no encontrada` | Unknown plate; the locality is the one of the nearest plate on the block |
| `Dirección no encontrada` | Neither the plate nor its block is known; the locality is the written one or, without it, an estimate or `BOGOTA` |
| `Revisar código postal` | The postal code belongs to another locality; common at the edges, where the two official maps differ |

An address with only two roads (`Calle 100 con carrera 15`, `Calle 59 # 80`) gets the locality of the plates at their
crossing, without an alert.

The postal code is the one of the exact plate. With `Placa no encontrada` it is the one of the nearest plate on the
block, and a crossing only gets one when all its plates share it. It is blank when the locality is estimated or only
written.

A row without address or locality gets `BOGOTA` and `Dirección incompleta`, unless it has no data at all.

For `Dirección incompleta` and `Dirección no encontrada`, the written locality is the only one named in the `LOCALIDAD`
column or in the address. If two different ones are named, `ARREGLO` is `BOGOTA`. Names of roads, buildings and
neighborhoods ("avenida Suba", "barrio Kennedy") do not count.

The estimate takes the closest known block along the road or its crossing road, up to 10 roads away. Hiding 749 real
crossings and estimating the 4,381 addresses that were then not found, it was right in 95% of the answers, and left 1%
without one. Farther than that it is no better than a guess, so `ARREGLO` is `BOGOTA`.

`Placa no encontrada` and `Dirección no encontrada` do not mean the address is wrong: new, rural and informal
plates are often missing. `POST /localities` does the same for one address:
`{"address": "...", "locality": "..."}` returns
`{"correction": "...", "alert": "...", "postalCode": "..."}`.

### Verified addresses

A list of addresses whose locality, and optionally postal code, a person already verified. It is looked up before the plates, and ignores
differences in writing and complements. Because it holds real addresses, it is **off by default and on the public
demo**; `dotnet run` turns it on through the launch profile.

- Add addresses in the web UI, one by one or with a `.csv` or `.xlsx` file with `DIRECCION` and `LOCALIDAD`.
  A file returned by `/localities/batch` also works: rows that still have a text in `ALERTAS` are skipped, and
  `ARREGLO` wins over `LOCALIDAD`. `CODIGO POSTAL` is saved when present; without it, the one of the plate is used
  if its locality is the verified one.
- Nothing is saved without confirming a summary first (`confirm=true` in the API).
- The list is `DoorstepCO/verified-addresses.csv` in the local application data folder (`%LOCALAPPDATA%` on
  Windows). A dated copy is kept before every change and never deleted.

| Setting | Default |
|---|---|
| `VerifiedAddresses:Enabled` | `false` |
| `VerifiedAddresses:Path` | The path above |
| `Plates:Path` | The plate database included in the build |

### Plate database

`src/DoorstepCO.Api/Data/placas.zip` holds a read-only SQLite database that every build unzips, so there is nothing
to download or configure. It is adapted from three open datasets of
[Datos Abiertos Bogotá](https://datosabiertos.bogota.gov.co/), all under
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/): *Placa Domiciliaria* (Unidad Administrativa Especial de
Catastro Distrital, November 2026), *Localidad* (August 2022) and *Código Postal para Bogotá* (IDECA, July 2024).
Each plate was matched to the locality and the postal code that contain it. The MIT license of this repository does not cover the data.

## Development

```bash
dotnet build
dotnet test
dotnet format --verify-no-changes
```

Pushing a `v*` tag (for example `v0.2.0`) publishes `DoorstepCO.Core` to NuGet with that version.

## Behavior changes in 0.3.0

Doorstep CO is now scoped to Bogotá. The public API only gains the
`DoorstepCO.Core.Localities` namespace, `AddressIssue.Detail` and new issue codes, but some results change:

- `RoadNumberOutOfRange` uses Bogotá's limits per axis: calles and diagonals up to 245, carreras and
  transversals up to 160, Sur and Este included. The crossing road is checked against the other axis, so
  `calle 80 # 200-12` is now flagged (it was accepted up to 300).
- Roads with two letters, as in Medellín (`44AE`), are still read but flagged with `DoubleLetterRoad`: none of the
  6,707 roads in Bogotá's cadastre has them. Other formats from other cities are no longer documented or supported.
- A dash can separate the crossing road: `carrera 10a - 25b - 40`. A comma no longer joins the crossing road and the
  plate number: `carrera 10 # 204, 305` is now unparseable.
- `autopista norte` is read as `AK 45` and `avenida ciudad de cali` as `AK 86`.
- `PROBLEMAS` is written in Spanish. The messages of the library and of `POST /normalize` stay in English, and
  `AddressIssue.Detail` holds the text they quote.
- An address is found after other text (`TextBeforeAddress`), and a repeated road type is read once: `calle calle 59`.
- Two roads without a plate number get the locality of their crossing.
- More incomplete writing is read: `calle # 59 # 80-12`, `calle 59 #-80-12`, `calle 6cno. 82-25`, `cale`, `car`, and
  `calle 59 # 8012`, which is flagged with `JoinedPlateNumber`.
- `59abis` and the road letter N (`78n # 38-10`) are recognized, as are `apart` and `dig`.

## Behavior changes in 0.2.0

The public API only gains members (`Address.Remarks`, `RoadNumber.SecondLetter` and new enum values), so code
written for 0.1.0 still compiles. Some results change:

- `Address.Remarks` holds unrecognized trailing text, and `AddressFormatter.Format` appends it, so
  `Normalized` keeps it instead of dropping it.
- `ValidationResult.Normalized` is not `null` for complement-only addresses even though `Address` is.
- Plate numbers are formatted with at least two digits (`4 05` instead of `4 5`).
- The batch output has `CONFIANZA` and `PROBLEMAS` columns after `NORMALIZADA`.

## License

[MIT](LICENSE)
