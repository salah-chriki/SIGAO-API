# Change coupling — `SIGAO-3`

343 commits analysed (non-merge, since 2000-01-01); 12 bulk commits (> 30 files) skipped.
Pairs shown: shared commits ≥ 4 and degree ≥ 50%.

## Hotspots (most-revised files)

| revisions | file |
|---:|---|
| 59 | `src/app/dao/[id]/components/sm-dao-view.tsx` |
| 42 | `src/app/dao/[id]/components/st-dao-view.tsx` |
| 37 | `src/app/dao/[id]/components/ce-dao-view.tsx` |
| 36 | `src/stores/auth-store.ts` |
| 35 | `src/app/dao/[id]/components/sb-dao-view.tsx` |
| 34 | `src/app/daos/page.tsx` |
| 29 | `package.json` |
| 29 | `src/app/projects-cadres/page.tsx` |
| 27 | `src/app/dao/[id]/components/sor-dao-view.tsx` |
| 27 | `src/app/dao/[id]/components/tp-dao-view.tsx` |
| 25 | `src/components/layout/header.tsx` |
| 24 | `src/app/dao/new/page.tsx` |
| 24 | `src/app/dao/[id]/components/admin-dao-view.tsx` |
| 23 | `src/components/shared/editable-dao-documents.tsx` |
| 23 | `src/app/dao/[id]/components/sm-dao-actions/contracting-actions.tsx` |
| 21 | `src/app/dao/[id]/components/sm-dao-actions/validation-actions.tsx` |
| 21 | `src/app/dashboard/admin/reports/page.tsx` |
| 20 | `src/lib/data.ts` |
| 20 | `src/models/project.ts` |
| 17 | `src/components/layout/login-form.tsx` |
| 17 | `src/stores/project-store.ts` |
| 16 | `src/app/dao/[id]/page.tsx` |
| 14 | `src/app/projects-cadres/[id]/page.tsx` |
| 14 | `src/stores/notification-store.ts` |
| 14 | `src/components/shared/project-card.tsx` |

## Coupled pairs

| degree | shared | file A | file B |
|---:|---:|---|---|
| 100% | 27 | `src/app/dao/[id]/components/sor-dao-view.tsx` | `src/app/dao/[id]/components/tp-dao-view.tsx` |
| 100% | 5 | `cypress/e2e/passasion-phse/2-SM-step.cy.ts` | `cypress/e2e/passasion-phse/3-CE-step.cy.ts` |
| 100% | 5 | `cypress/e2e/passasion-phse/2-SM-step.cy.ts` | `cypress/e2e/passasion-phse/6-ST-step.cy.ts` |
| 100% | 5 | `cypress/e2e/passasion-phse/2-SM-step.cy.ts` | `cypress/e2e/passasion-phse/7-SB-step.cy.ts` |
| 100% | 5 | `cypress/e2e/passasion-phse/2-SM-step.cy.ts` | `cypress/e2e/passasion-phse/8-SM-step.cy.ts` |
| 100% | 5 | `cypress/e2e/passasion-phse/3-CE-step.cy.ts` | `cypress/e2e/passasion-phse/6-ST-step.cy.ts` |
| 100% | 5 | `cypress/e2e/passasion-phse/3-CE-step.cy.ts` | `cypress/e2e/passasion-phse/7-SB-step.cy.ts` |
| 100% | 5 | `cypress/e2e/passasion-phse/3-CE-step.cy.ts` | `cypress/e2e/passasion-phse/8-SM-step.cy.ts` |
| 100% | 5 | `cypress/e2e/passasion-phse/6-ST-step.cy.ts` | `cypress/e2e/passasion-phse/7-SB-step.cy.ts` |
| 100% | 5 | `cypress/e2e/passasion-phse/6-ST-step.cy.ts` | `cypress/e2e/passasion-phse/8-SM-step.cy.ts` |
| 100% | 5 | `cypress/e2e/passasion-phse/7-SB-step.cy.ts` | `cypress/e2e/passasion-phse/8-SM-step.cy.ts` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` | `src/app/daos/[id]/components/sm-dao-view.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` | `src/app/daos/[id]/components/sor-dao-view.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` | `src/app/daos/[id]/components/sm-dao-view.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` | `src/app/daos/[id]/components/sor-dao-view.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` | `src/app/daos/[id]/components/sm-dao-view.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` | `src/app/daos/[id]/components/sor-dao-view.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` | `src/app/daos/[id]/components/sm-dao-view.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` | `src/app/daos/[id]/components/sor-dao-view.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` | `src/app/daos/[id]/components/sm-dao-view.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` | `src/app/daos/[id]/components/sor-dao-view.tsx` |
| 100% | 5 | `src/app/daos/[id]/components/sm-dao-view.tsx` | `src/app/daos/[id]/components/sor-dao-view.tsx` |
| 100% | 4 | `src/app/daos/[id]/components/ce-dao-view.tsx` | `src/app/daos/[id]/components/generate-contract-form.tsx` |
| 100% | 4 | `src/app/daos/[id]/components/ce-dao-view.tsx` | `src/app/daos/[id]/components/provisional-timeline.tsx` |
| 100% | 4 | `src/app/daos/[id]/components/generate-contract-form.tsx` | `src/app/daos/[id]/components/provisional-timeline.tsx` |
| 93% | 7 | `src/app/dao/[id]/components/sm-dao-actions/execution-actions.tsx` | `src/app/dao/[id]/components/sm-dao-actions/liquidation-actions.tsx` |
| 91% | 5 | `cypress/e2e/passasion-phse/2-SM-step.cy.ts` | `cypress/e2e/passasion-phse/4-SM-step.cy.ts` |
| 91% | 5 | `cypress/e2e/passasion-phse/3-CE-step.cy.ts` | `cypress/e2e/passasion-phse/4-SM-step.cy.ts` |
| 91% | 5 | `cypress/e2e/passasion-phse/4-SM-step.cy.ts` | `cypress/e2e/passasion-phse/6-ST-step.cy.ts` |
| 91% | 5 | `cypress/e2e/passasion-phse/4-SM-step.cy.ts` | `cypress/e2e/passasion-phse/7-SB-step.cy.ts` |
| 91% | 5 | `cypress/e2e/passasion-phse/4-SM-step.cy.ts` | `cypress/e2e/passasion-phse/8-SM-step.cy.ts` |
| 89% | 4 | `src/app/api/documents/[documentId]/download/route.ts` | `src/app/api/documents/dao/[daoId]/route.ts` |
| 89% | 4 | `src/app/daos/[id]/components/ce-dao-view.tsx` | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/ce-dao-view.tsx` | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/ce-dao-view.tsx` | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/ce-dao-view.tsx` | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/ce-dao-view.tsx` | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/ce-dao-view.tsx` | `src/app/daos/[id]/components/sm-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/ce-dao-view.tsx` | `src/app/daos/[id]/components/sor-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/generate-contract-form.tsx` | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/generate-contract-form.tsx` | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/generate-contract-form.tsx` | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/generate-contract-form.tsx` | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/generate-contract-form.tsx` | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/generate-contract-form.tsx` | `src/app/daos/[id]/components/sm-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/generate-contract-form.tsx` | `src/app/daos/[id]/components/sor-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/provisional-timeline.tsx` | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/provisional-timeline.tsx` | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/provisional-timeline.tsx` | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/provisional-timeline.tsx` | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/provisional-timeline.tsx` | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/provisional-timeline.tsx` | `src/app/daos/[id]/components/sm-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/provisional-timeline.tsx` | `src/app/daos/[id]/components/sor-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` | `src/app/daos/[id]/components/sm-dao-actions/execution-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/add-submission-dialog.tsx` | `src/app/daos/[id]/components/tp-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` | `src/app/daos/[id]/components/sm-dao-actions/execution-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/award-actions.tsx` | `src/app/daos/[id]/components/tp-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` | `src/app/daos/[id]/components/sm-dao-actions/execution-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/bidding-actions.tsx` | `src/app/daos/[id]/components/tp-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/execution-actions.tsx` | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/execution-actions.tsx` | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/execution-actions.tsx` | `src/app/daos/[id]/components/sm-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/execution-actions.tsx` | `src/app/daos/[id]/components/sor-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/liquidation-actions.tsx` | `src/app/daos/[id]/components/tp-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-actions/publication-actions.tsx` | `src/app/daos/[id]/components/tp-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sm-dao-view.tsx` | `src/app/daos/[id]/components/tp-dao-view.tsx` |
| 89% | 4 | `src/app/daos/[id]/components/sor-dao-view.tsx` | `src/app/daos/[id]/components/tp-dao-view.tsx` |
| 84% | 27 | `src/app/dao/[id]/components/ce-dao-view.tsx` | `src/app/dao/[id]/components/sor-dao-view.tsx` |
| 84% | 27 | `src/app/dao/[id]/components/ce-dao-view.tsx` | `src/app/dao/[id]/components/tp-dao-view.tsx` |
| 84% | 8 | `src/app/dao/[id]/components/sm-dao-actions/bidding-actions.tsx` | `src/app/dao/[id]/components/sm-dao-actions/execution-actions.tsx` |
