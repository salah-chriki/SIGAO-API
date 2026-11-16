# Document versions, review and archiving — step 1: evidence

2026-11-16. No code changed. Data source: the local database `SIGAO_DB_RUN` (test data; no production data exists yet).

## 1. What the code does today

| Point | Where | Fact |
|---|---|---|
| Replace | `Services/DocumentManagementService.cs` (ReplaceDocumentFileAsync, ~l. 443–496) | Stores the new file, bumps `FileVersion`, then **deletes the old file**. Version N−1 cannot be recovered. |
| Delete | `Controllers/DocumentsController.cs` DeleteDocument → `DocumentManagementService.DeleteDocumentAsync` → `Repository.DeleteAsync` | **Hard delete**: `DbSet.Remove` on the row, then the file is deleted. No soft-delete column. |
| Reading records | FK `FK_DocumentConsultations_Documents_DocumentId` | `ON DELETE CASCADE`: deleting a document also **erases the proof that validators read it**. |
| Delete reason | DocumentsController | Required only when an SM deletes the file of an inactive uploader. Otherwise optional. |
| Hash | `Document` | No content hash. Nothing proves which bytes were read or approved. |
| Stage at the time | AuditLogs `Document.Replace` / `Document.Delete` | The stage is not recorded with the event, so "replaced during VALIDATION_CE" can only be guessed from the current stage. |
| Review | `StageTransition` (Kind = return, Remark) | Rejection exists **only at dossier level** (return to an earlier stage with free text). Nothing ties a decision to a document or a version. |

## 2. What the data shows (SIGAO_DB_RUN)

- 270 documents; **14 have FileVersion = 2** → 14 earlier files destroyed.
  - By category: CPS 10, Note de présentation 2, Avis 2.
- Audit: 313 uploads, 14 replacements, 4 renames, **9 deletions — 0 with a reason**.
  - Deleted: 4 Avis, 4 Autre, 1 Note de présentation.
- Where replacements/deletions happened (DAO's *current* stage, an approximation — see §1):
  - Replacements: 5 in VALIDATION_ESTIMATION_SB, 5 in VALIDATION_CE, 3 in ELABORATION, 1 in CONTRACTING.
  - Deletions: 4 in VALIDATION_CE, 1 in ELABORATION, 4 on DAOs no longer present.
  - Files are being changed **during the validation stages**, which is when version-level proof matters most.
- 350 reading records; 1 points to a version whose file no longer exists. Reading records of the 9 deleted documents: none left (cascade).
- Returns for correction: 7 × VALIDATION_SM → ELABORATION, 6 with a remark. Most remarks are test strings. The one real-looking remark asks to complete the CPS and attach the note de présentation. **It names two documents and two different problems (incomplete, missing)**: a single dossier-level text cannot say which is which, or when each was resolved.
- Storage: **1** of 270 rows points to a file missing on disk.
  - Corrected during step 4. The figure of 26 first given here came from a shell check that mishandled file names with spaces and accents; the `--migrate` backfill, which reads files the way the API does, finds 1.

## 3. The rules found

**Procurement — arrêté n° 1692-23 du 23 juin 2023** relatif à la dématérialisation des procédures, des documents et des pièces relatifs aux marchés publics. It applies **article 141 of décret n° 2-22-431 du 8 mars 2023**. Source: TGR compilation "Arrêtés d'application, Edition 2023".
- Art. 53: documents and pièces provided for by the decree are established, **conserved** and transmitted in electronic form. The portal gives the maître d'ouvrage a dedicated storage space.
- Art. 56: documents exchanged are **signed electronically** through the portal.
- Art. 57: every exchange through the portal is **automatically timestamped** (date and time).
- Art. 60(c): the document-dematerialisation provisions apply from 1 July 2024.

**Archives — loi n° 69-99** and its décret d'application **n° 2-14-267 du 4 novembre 2015**:
- Art. 5: each public body runs a management programme for its current and intermediate archives, together with Archives du Maroc.
- Art. 9: each body keeps a **calendrier de conservation** that sets how long current and intermediate archives are kept and what happens to them at the end.
- Elimination follows the décret's rules. Public archives become freely accessible after 30 years (longer in some cases).

**Not found:**
- The text of the decree itself: the articles on DAO content and approval, and on changing a DAO after publication. The fetched file holds only the arrêtés, and the other copy was unreachable.
- Any retention duration for procurement files. The durations are in ONSSA's own calendrier de conservation, not in the law.

What this means for the design:
- The legal record of what was exchanged with bidders is the **PMMP portal** (timestamped and signed there). SIGAO's archive is the internal record of how the dossier was prepared and validated.
- SIGAO must keep that record intact. It must not delete anything on its own: elimination is a decision under the calendrier, made by the archive service.

## 4. Proposed vocabulary (to confirm)

Decision on **one version** of a document, by the role that holds the dossier at a review stage:

| State | Meaning | Badge (icon + label + colour) | Rules |
|---|---|---|---|
| En attente d'examen | Uploaded, no decision yet at this stage | clock · neutral | Default for a new version. |
| Conforme | Approved as is | check · green | |
| Conforme avec réserves | Can go forward; listed points must be fixed | check + warning · amber | ≥ 1 réserve |
| Non conforme | Must be replaced | x · red | ≥ 1 motif |
| Remplacée | A newer version exists | history · grey | Keeps its last decision visible; never inherits one. |
| Retirée | Withdrawn instead of deleted | archive-x · grey, struck | Reason required (≥ 5 characters, as today). File and reading records kept. |

Dossier level: **Archivé** (frozen at contractualisation, read-only, with a manifest of versions, hashes and decisions).

Rejection reasons (motifs/réserves): a category, an optional reference (article, clause or section), and a text of ≥ 5 characters.
- Pièce incomplète
- Non-conformité réglementaire (article cited)
- Incohérence entre pièces (CPS / RC / estimation / avis)
- Erreur matérielle (montant, date, nom)
- Forme : non signée, illisible, mauvais format
- Mauvaise pièce ou mauvaise version
- Autre

"Pièce manquante" is a fault of the dossier, not of a version. It stays on the dossier return. It is resolved when the missing category gets a first version.

## 5. Decisions (answered 2026-11-16)

The user accepted proposals 1–5 as written. Proposal 6 was declined: the reasons list carries no decree citations, and the reference field stays free text.

Proposals as they were put to the user:

1. **Who reviews which category at which stage?** Proposal: a decision belongs to (version, review stage). VALIDATION_CE reviews again what VALIDATION_SM approved, and VALIDATION_ESTIMATION_SB reviews only the estimation-related pieces.
2. **Does "Conforme avec réserves" block moving forward?** Proposal: no. The réserves must be answered by the next version, and are shown to the next stage.
3. **Must a dossier return name at least one "Non conforme" version or a missing piece?** Proposal: yes. The free-text remark stays as a summary.
4. **Retention:** ONSSA's calendrier de conservation for procurement files (who holds it?). Proposal until it is known: SIGAO deletes nothing and stores a retention category, not a date.
5. **Electronic signature** (arrêté art. 56): out of scope in SIGAO? Proposal: yes. SIGAO records the SHA-256 and the timestamp; signing stays on the PMMP portal.
6. **Decree text:** a text copy of décret 2-22-431 is needed (articles on DAO approval and modification) to cite exact articles in the reasons list.

## 6. Step 2 done (2026-11-16): every version is kept

- **`DocumentVersions` table** (migration `20261116175919_DocumentVersionsAndWithdrawal`), append-only, one row per file:
  number, storage path, file name, size, type, SHA-256, who put it there, `Backfilled`.
- **Rows are written by `Data/DocumentVersionInterceptor.cs`** in the same SaveChanges whenever a document is added or its Url changes. That covers every code path, including the metadata update that could change the file without bumping `FileVersion`; it now bumps it.
- **Replace keeps the earlier file** on disk.
  - `FileStorageService.CalculateFileHashAsync` was opening the URL instead of the file path, so it always returned an empty hash. Fixed.
- **Delete is now a withdrawal**, for both single and bulk delete:
  - `WithdrawnAt`, `WithdrawnBy` and `WithdrawalReason` are set on the document, and a global query filter hides it.
  - Its files, versions and reading records stay.
  - Deleting a whole project (a data correction) still removes everything, now including withdrawn documents and every version's file.
- **`--migrate` runs `DocumentVersionBackfill`** (idempotent). It gives each existing document one `Backfilled` row for its current file, with the hash of the bytes on disk, and reports files it cannot read and earlier versions already lost.
- **API:**
  - `GET /api/documents/{id}/versions` lists the versions and `earliestKept`.
  - `GET /api/documents/{id}/versions/{n}/download[?preview=true]` returns one version's file, under the same read rule and headers as the current download, with the ETag set to its SHA-256.
- **Tests:** `tests/Sigao.Api.Tests/Documents/DocumentVersionsTests.cs`.

**Left for later steps:**
- A withdrawal reason is still required only in the existing case (an SM removing an inactive uploader's file). Requiring it always needs both web delete dialogs to ask for it, so it ships with step 5. The older `EditableDaoDocuments` component sends no reason.
- A withdrawn document's `/history` and `/versions` answer 404. They become visible in the archive view (step 4).

## 7. Step 3 (2026-11-16): reviews per version

- **Tables** (migration `20261116180849_DocumentReviews`):
  - `DocumentReviews`: append-only; the latest row for (document, version, stage) is the decision.
  - `ReviewFindings`: motifs, réserves and missing pieces, with the editor's answer and the version that answers it.
- **Who reviews** (`DossierPolicy`): SM at VALIDATION_SM and CE at VALIDATION_CE review every piece; SB at VALIDATION_ESTIMATION_SB reviews only the CPS and the note de présentation.
  - **Assumption to confirm:** there is no "estimation" document category, so these are the pieces taken to carry the estimation.
- **Rules** (`Services/DocumentReviewService.cs`, server only):
  - Only the stage holder can decide.
  - Only on the current version, sent as `version`; an older one answers 409 VERSION_CHANGED.
  - Never on a version you uploaded.
  - Only after reading that version at this stage.
  - « Non conforme » needs ≥ 1 motif, « avec réserves » needs ≥ 1 réserve, « conforme » has none. Each text is 5–2000 characters, with an optional reference of up to 200.
  - A missing piece can only be declared for a category the dossier lacks.
  - An answer needs a newer version of the piece (or, for a missing piece, the piece itself), and must come from a role that can edit at the current stage.
- **Gates** (`Services/ReviewGates.cs`, called by `DossierService.EnsureStageChangeAllowedAsync`):
  - Always on, with dossier v2:
    - No forward move from a review stage while a piece's current version is « non conforme » there (DOCUMENTS_REJECTED).
    - Resubmission needs an answer to every open motif and missing piece (FINDINGS_UNANSWERED). Réserves never block.
  - With `DocumentManagement:VersionReviewsRequired` (off by default until the web app shows reviews in step 5):
    - Every required piece needs a decision before the reviewer moves the DAO on (DOCUMENTS_NOT_REVIEWED).
    - A return must name a « non conforme » version or a missing piece (RETURN_WITHOUT_FINDING).
- **API:**
  - `POST /api/documents/{id}/reviews`
  - `POST /api/documents/dao/{projectId}/missing-pieces`
  - `POST /api/documents/findings/{id}/answer`
  - `GET /api/documents/dao/{projectId}/reviews`: each piece's badge state at the current stage (`pending` / `approved` / `approved_with_reservations` / `rejected`), the last decision at any stage, and open points.
- **Not inherited:** a new version starts « en attente d'examen » at every stage. Earlier versions keep their decisions and are shown as « remplacée » by number.
- **Project deletion** removes the dossier's decisions and findings.
- **Tests:** `tests/Sigao.Api.Tests/Documents/DocumentReviewsTests.cs`, on their own database with reviews required.

## 8. Step 4 (2026-11-16): archive

- **When:** a dossier is archived in the same transaction as the move that ends contractualisation, i.e. into EXECUTION, RECEPTION, LIQUIDATION or CLOSED (`DossierPolicy.IsFrozenStage`). The hook is in `ProjectService.UpdateAsync`.
- **What it locks:**
  - Documents can't be uploaded, replaced, renamed or withdrawn by anyone, Admin included (`DossierService.EditRefusalAsync`, 403 STAGE_LOCKED). Points can't be answered.
  - An archived dossier can't be deleted (409 DOSSIER_ARCHIVED).
- **`DossierArchives` table** (migration `20261116181622_DossierArchives`): one row per dossier, holding:
  - the frozen manifest (canonical JSON) and its SHA-256;
  - from/to stage and who froze it;
  - the retention category: `marche` when the dossier left CONTRACTING, else `appel_infructueux` (AWARDING → CLOSED is an unsuccessful tender);
  - the legal hold (flag, reason, who, when; administrators only).
- **Manifest** (`sigao-dossier-archive/1`), built by `Services/DossierArchiveService.cs`. It holds the stage moves and every document, withdrawn ones included (with who and why). For each document: every version (name, size, type, SHA-256, who, when, backfilled) and every review decision, with its points and answers. Missing pieces are listed too.
- **API** (`Controllers/ArchiveController.cs`, scope-checked):
  - `GET /api/archive/{projectId}`: the frozen view, or the live manifest marked `archived: false` before the freeze.
  - `GET /api/archive/{projectId}/manifest`: the stored file, byte for byte.
  - `GET /api/archive/{projectId}/verify`: re-reads every file and the manifest. Each file comes back ok / mismatch / missing / unhashed, and there is an overall `intact` result.
  - `GET /api/archive/{projectId}/documents/{id}/versions/{n}/download`: any version, withdrawn documents included.
  - `PUT /api/archive/{projectId}/legal-hold`: administrators only, reason of 5–1000 characters.
- **`--migrate` runs `DossierArchiveBackfill`** after the version backfill (idempotent). It archives dossiers already past contractualisation, marked `Backfilled`.
- **Checked on a throwaway copy of `SIGAO_DB_RUN`** (restored from a backup, then dropped):
  - The 3 migrations applied.
  - 270 version rows were rebuilt, 1 without a readable file, with 14 earlier files lost.
  - The 1 closed dossier was archived as `appel_infructueux`.
  - A second run changed nothing.
- **Tests:** `tests/Sigao.Api.Tests/Documents/DossierArchiveTests.cs`. The full API suite passes: 358/358.
- **Retention:** SIGAO stores a category, not a duration, and deletes nothing. The durations come from ONSSA's calendrier de conservation (decision 4).

## 9. Step 5 (2026-11-16): web screens, rules switched on

**API**
- A withdrawal always needs a reason of ≥ 5 characters (single and bulk), checked after the stage lock (REASON_REQUIRED).
- `DocumentManagement:VersionReviewsRequired` is now **on by default**. Moving on needs a decision on every required piece, and a return must name a rejected or missing piece.
  - The test factory turns it off for the older workflow suites; `DocumentReviewsTests` turns it on.

**Web (SIGAO-3)**
- **Shared rules and labels:** `src/lib/document-review.ts`, mirroring `ReviewGates.cs`; tested in `src/lib/__tests__/document-review.test.ts`.
  - Badges always carry an icon and a label: En attente d’examen (clock), Conforme (check, green), Conforme avec réserves (warning, amber), Non conforme (x, red), Remplacée (history, grey).
- **Data hook:** `src/hooks/use-dao-reviews.ts`. It loads `/api/documents/dao/{id}/reviews`, ignores malformed answers, and keeps every open view in step through a window event.
- **Documents section** (`dao-documents-v2/documents-section.tsx`, `review-parts.tsx`):
  - each file's badge, decided by whom and when;
  - « Décider » / « Modifier » for the stage's reviewer, once they have read the version;
  - a decision dialog with the three choices, ≥ 1 motif or réserve with a category, optional reference and text;
  - open points under each file, with « Répondre » for the editor once a newer version is in;
  - « Signaler comme manquante » on an empty piece (not on « Autres documents »);
  - a reviewer summary « x sur y pièces examinées · x sur y lues »;
  - for the editor, a summary line listing the points to answer before resubmitting;
  - « Retirer du dossier… » with a mandatory reason, replacing « Supprimer ».
- **History dialog:** a « Versions » list with each version's file name, size, SHA-256, who and when, its decisions, a download, and a note when earlier versions were lost.
- **Archive panel** (`archive-panel.tsx`) on archived dossiers:
  - date, retention category and manifest SHA-256;
  - manifest download and « Vérifier l’intégrité »;
  - withdrawn documents with their versions;
  - legal hold, administrators only.
- **Decision buttons** (SM, CE, SB views) follow the same rules as the server:
  - « Transmettre » / « Valider » wait for decisions and stay blocked while a piece is « non conforme »;
  - « Retourner » / « Demander des révisions » wait for a « non conforme » or missing piece;
  - the ST's « Soumettre » waits for every motif and missing piece to be answered.

**Checked**
- API: 359/359.
- Web unit tests: all pass except 4 known failures that predate this work:
  - 3 award-text snapshots in `sm-actions.characterization` (the award wording in `src/lib/award-history.ts` changed at 17:48);
  - `design-tokens.arch`, already failing on older files.
- Playwright, run on a preview API (:5011, on a migrated copy of `SIGAO_DB_RUN`) and web (:3001):
  - `e2e/scenarios/document-reviews.spec.ts` (new): reject with a motif → return → version 2 → answer → resubmit → approve; history versions; archive panel, check and manifest; axe clean on the section and both dialogs;
  - `e2e/scenarios/dao-documents-v2.spec.ts` (updated);
  - `e2e/workflows/full-journey.spec.ts`.
  - All pass. The two older specs also had out-of-date stage labels (« Examen SM ») and a removed « Statut du dossier » region; both are updated.
- `e2e/helpers/dao.ts`: `consultAllDocumentsViaUi` now also approves each piece (`approveAllDocumentsViaUi`).

**Note for deployment:** a relative `FileStorage:StoragePath` resolves from the process's working directory. An API started from another folder looks for files elsewhere, and the integrity check then reports them « introuvable ». Production should use an absolute path, or always start from the API folder.

## 10. Decision and questionnaire (2026-11-16)

**Decision (user):** only the person who uploaded a file may upload its next version, plus an administrator, or the SM when the uploader's account is deactivated. This is the rule the server already applied (`DocumentPermissionService.ValidateModifyPermissionAsync`); it stays.
- The motif box now shows « Déposer une nouvelle version » to whoever may replace the file.
- Any other editor is told who can: « Seul X, qui a déposé ce fichier, peut en déposer une nouvelle version. »

**Questionnaire:** a « Documents du dossier » step was added to the consultation (`Consultation/Questionnaire.cs`, version 1 → 2). It collects the open document questions. Each rule question states the rule SIGAO applies today and offers « Je ne sais pas »; they all appear under « Règles à confirmer ».

| Key | Asked of | Question (today's rule) |
|---|---|---|
| documents.requiredPieces (+ other, reference) | ST, SM, CE, SB, other | Pieces required before submitting (avis, RC, CPS, note) |
| documents.addAfterSubmit | ST, SM, CE | Can a required piece be added after submission? (documents audit, item 13) |
| documents.expectedStages (+ detail) | ST, SM | Accord DG before publication, marché at contractualisation, OS at the start (`expectedAt`, unconfirmed) |
| documents.reviewedPieces | SM, CE, SB | Pieces reviewed one by one (SM/CE all; SB CPS + note: my assumption) |
| documents.reserves | SM, CE, SB | « Avec réserves » lets the dossier move on (decision 2) |
| documents.reasonCategories (+ detail) | SM, SB | Do the motif categories cover your cases? (the CE already has circuit.ce) |
| documents.replaceRejected | ST, SM, other | Who may upload the next version of a rejected piece (uploader only) |
| documents.addAtStage | SM, CE, SB | Do validators add pieces themselves? (documents audit, item 11) |
| documents.signature | ST, SM, CE, SB | Where pieces are signed (SIGAO records SHA-256, no e-signature: decision 5) |
| documents.archiveFreeze | ST, SM, SB | Freeze at the end of contractualisation (step 4) |
| documents.retention (+ who, duration) | everyone | ONSSA's retention schedule (loi 69-99 art. 9; decision 4) |
| documents.formats (+ other) | everyone | Formats beyond PDF / Word / Excel |
| documents.maxSize (+ needed) | everyone | Is 10 MB per file enough? |

- The « Brief pour Claude Code » now points the Documents theme at `DossierPolicy.cs`, `DocumentReviewService.cs` / `ReviewGates.cs` and `DossierArchiveService.cs`.
- **Tests:**
  - API 359/359, with the consultation fixtures updated.
  - Web consultation tests 213/213.
  - `e2e/scenarios/consultation.spec.ts` walks the new step, with axe, and passes. It ran on a preview API and web against a copy of the database, dropped afterwards.
