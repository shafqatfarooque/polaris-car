# Account management

The user requested an administrator account and account-creation screen on 4 December 2026.

The three PDF business roles remain Car.Initiator, Car.Owner and Car.Approver. Account.Administrator is a separate provisioning permission; it grants no CAR workflow capability by itself. The protected local command creates the first administrator. The browser cannot grant administrator permission.

Sign in as admin@acme.test and choose Accounts. The administrator can list accounts and create synthetic @acme.test accounts with Initiator, Owner or Approver roles. Passwords use ASP.NET Core Identity hashing and the existing 12-character minimum, uppercase/lowercase/number/symbol requirements. No public registration or self-selected roles.

Readable local passwords are saved only in ignored .local/DEMO-ACCESS.txt and .local/NAMED-USER-ACCESS.txt. The original seeded aliases and their passwords are unchanged.

Administrator bootstrap/reset: set CAR_LOCAL_ACCOUNTS_JSON privately to a JSON object mapping the three named emails and admin@acme.test to passwords, then run the Development-only --configure-local-access command. This explicitly resets those local passwords; it never logs them. Normal --provision-demo-users remains non-resetting.

Verification: browser login passed for all four accounts; administrator created casey.demo@acme.test with Initiator role; business-role endpoint tests deny account list/create; anonymous access denied. No password hashes or security fields are exposed by account listing. User creation and role grant share a SQL transaction.

Account editing, deletion, in-browser password resets and administrator grants are not exposed. Re-sign-in is required after a token expires. Live notifications remain dependent on approved resources.
