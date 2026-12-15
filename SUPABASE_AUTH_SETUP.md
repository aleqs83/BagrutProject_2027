# Supabase Auth setup for BagrutProject_2027

The app now creates and authenticates accounts through Supabase Auth. Account details are sent as Auth user metadata (name, first name, last name, birth date); passwords are handled only by Supabase Auth and are not stored in the app's User model or a local list.

## 1. Configure the app

Open Services/SupabaseSettings.cs and replace:
- ProjectUrl with the Project URL from Supabase Dashboard > Project Settings > API.
- PublishableKey with the project's publishable key (usually starts with sb_publishable_).

Do not use a service_role key or secret key in the MAUI app.

## 2. Check email confirmation

In Supabase Dashboard, open Authentication > Providers > Email and check the email-confirmation setting. If confirmation is enabled, a newly registered user must confirm the email before password login succeeds. The app displays a reminder in that case.

## 3. Test

1. Run the app and register using an email address not already registered in this Supabase project.
2. In Supabase Dashboard, open Authentication > Users and verify that the account appears.
3. If email confirmation is enabled, confirm the email.
4. Log in, close the app completely, reopen it, and log in again.

The previous accounts in the old DataRepo static lists were only sample/in-memory accounts. They were not migrated to Supabase. Register them again through the app (or create them using Supabase Auth).

## Notes

- The profile fields are stored in Supabase Auth user metadata for this first integration. A separate public.profiles table is not required for signup/login.
- Existing game data and the device-local wishlist implementation have not been migrated by this change.
- The app still needs a network connection to register or sign in.
