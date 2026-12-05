# Account management

The user requested an administrator account and account-creation screen on 4 December 2026.

The three PDF business roles remain Car.Initiator, Car.Owner and Car.Approver. Account.Administrator is a separate provisioning permission; it grants no CAR workflow capability by itself. The protected local command creates the first administrator. The browser cannot grant administrator permission.

Sign in as admin@acme.test and choose Accounts. The administrator can list accounts and create synthetic @acme.test accounts with Initiator, Owner or Approver roles. Passwords use ASP.NET Core Identity hashing and the existing 12-character minimum, uppercase/lowercase/number/symbol requirements. No public registration or self-selected roles.

Readable local passwords are saved only in ignored .local/DEMO-ACCESS.txt and .local/NAMED-USER-ACCESS.txt. The original seeded aliases and their passwords are unchanged.

Administrator bootstrap/reset: set CAR_LOCAL_ACCOUNTS_JSON privately to a JSON object mapping the three named emails and admin@acme.test to passwords, then run the Development-only --configure-local-access command. This explicitly resets those local passwords; it never logs them. Normal --provision-demo-users remains non-resetting.

Verification: browser login passed for all four accounts; administrator created casey.demo@acme.test with Initiator role; business-role endpoint tests deny account list/create; anonymous access denied. No password hashes or security fields are exposed by account listing. User creation and role grant share a SQL transaction.

Account editing, deletion, in-browser password resets and administrator grants are not exposed. Browser sign-in survives refresh and expires after eight hours of inactivity; sign-out or account/security/role changes end the browser session. Live notifications remain dependent on approved resources.


## Which account does what?

| Account | Workspace | Forms and actions | Cannot do |
| --- | --- | --- | --- |
| Alex Morgan (`alex.morgan@acme.test`) | Initiator dashboard; My requests | Create CAR, edit own Draft, assign owner/approver, open Draft, track own requests and evidence | Investigate, approve/close, cancel/reassign, manage accounts |
| Sam Taylor (`sam.taylor@acme.test`) | Owner dashboard; Assigned requests; My assignments | Record containment/root cause/corrective action on assigned CARs; submit for verification; evidence/history | Create CAR, edit another user's Draft, approve/close, cancel/reassign, manage accounts |
| Jordan Lee (`jordan.lee@acme.test`) | Approver dashboard; All requests; Awaiting review | Verify, close, return for correction, cancel with reason, reassign owner, oversee evidence/history; owner-stage work when assigned | Create CAR without Initiator role, edit another user's Draft |
| Administrator (`admin@acme.test`) | Account administration only | List users; create Initiator, Owner or Approver accounts | CAR dashboard, create/investigate/approve CARs, grant administrator through browser |

Demo order: Alex creates and opens a CAR assigned to Sam/Jordan; Sam records investigation and sends it to Verification; Jordan verifies and closes or returns it. Admin is for user provisioning only. Named users do not own imported seed records, so a fresh named-user dashboard may be empty.

The signed-in UI shows the role, scoped register label and a permissions summary. Local passwords stay in ignored access files. Verified all four account workspaces and create-button permissions through actual browser login.
