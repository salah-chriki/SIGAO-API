# Change coupling — `SIGAO-3`

271 commits analysed (non-merge, since 2000-01-01); 7 bulk commits (> 30 files) skipped.
Pairs shown: shared commits ≥ 4 and degree ≥ 50%.

## Hotspots (most-revised files)

| revisions | file |
|---:|---|
| 50 | `src/app/dao/[id]/components/sm-dao-view.tsx` |
| 35 | `src/app/dao/[id]/components/st-dao-view.tsx` |
| 32 | `src/stores/auth-store.ts` |
| 32 | `src/app/dao/[id]/components/ce-dao-view.tsx` |
| 32 | `src/app/dao/[id]/components/sb-dao-view.tsx` |
| 28 | `src/app/daos/page.tsx` |
| 25 | `src/app/projects-cadres/page.tsx` |
| 24 | `src/app/dao/[id]/components/sor-dao-view.tsx` |
| 24 | `src/app/dao/[id]/components/tp-dao-view.tsx` |
| 23 | `src/components/layout/header.tsx` |
| 21 | `src/components/shared/editable-dao-documents.tsx` |
| 21 | `src/app/dashboard/admin/reports/page.tsx` |
| 20 | `src/app/dao/[id]/components/admin-dao-view.tsx` |
| 20 | `src/app/dao/new/page.tsx` |
| 20 | `package.json` |
| 19 | `src/app/dao/[id]/components/sm-dao-actions/contracting-actions.tsx` |
| 19 | `src/models/project.ts` |
| 16 | `src/stores/project-store.ts` |
| 16 | `src/components/layout/login-form.tsx` |
| 16 | `src/app/dao/[id]/components/sm-dao-actions/validation-actions.tsx` |
| 15 | `src/lib/data.ts` |
| 14 | `src/stores/notification-store.ts` |
| 14 | `src/components/shared/project-card.tsx` |
| 14 | `src/app/dao/[id]/components/provisional-timeline.tsx` |
| 13 | `src/app/projects-cadres/[id]/page.tsx` |

## Coupled pairs

| degree | shared | file A | file B |
|---:|---:|---|---|
| 100% | 24 | `src/app/dao/[id]/components/sor-dao-view.tsx` | `src/app/dao/[id]/components/tp-dao-view.tsx` |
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
| 91% | 5 | `cypress/e2e/passasion-phse/2-SM-step.cy.ts` | `cypress/e2e/passasion-phse/4-SM-step.cy.ts` |
| 91% | 5 | `cypress/e2e/passasion-phse/3-CE-step.cy.ts` | `cypress/e2e/passasion-phse/4-SM-step.cy.ts` |
| 91% | 5 | `cypress/e2e/passasion-phse/4-SM-step.cy.ts` | `cypress/e2e/passasion-phse/6-ST-step.cy.ts` |
| 91% | 5 | `cypress/e2e/passasion-phse/4-SM-step.cy.ts` | `cypress/e2e/passasion-phse/7-SB-step.cy.ts` |
| 91% | 5 | `cypress/e2e/passasion-phse/4-SM-step.cy.ts` | `cypress/e2e/passasion-phse/8-SM-step.cy.ts` |
| 89% | 4 | `src/app/dao/[id]/components/sm-dao-actions/award-actions.tsx` | `src/app/dao/[id]/components/sm-dao-actions/liquidation-actions.tsx` |
| 89% | 4 | `src/app/dao/[id]/components/sm-dao-actions/execution-actions.tsx` | `src/app/dao/[id]/components/sm-dao-actions/liquidation-actions.tsx` |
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
| 86% | 24 | `src/app/dao/[id]/components/ce-dao-view.tsx` | `src/app/dao/[id]/components/sor-dao-view.tsx` |
| 86% | 24 | `src/app/dao/[id]/components/ce-dao-view.tsx` | `src/app/dao/[id]/components/tp-dao-view.tsx` |
| 82% | 23 | `src/app/dao/[id]/components/sb-dao-view.tsx` | `src/app/dao/[id]/components/sor-dao-view.tsx` |
