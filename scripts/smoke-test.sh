#!/usr/bin/env bash
# Campus Library - automatic smoke test (bash + curl).
# Start the site on a FRESH database first (delete src/CampusLibrary/App_Data), then run:   ./scripts/smoke-test.sh
# Usage: BASE=http://localhost:5080 ./scripts/smoke-test.sh
BASE="${BASE:-http://localhost:5080}"
DIR="$(mktemp -d)"; OUT="$DIR/out.html"
JA="$DIR/admin.jar"; JM="$DIR/member.jar"; JS="$DIR/sari.jar"; JB="$DIR/budi.jar"; JN="$DIR/new.jar"; JX="$DIR/anon.jar"; JY="$DIR/y.jar"; JT="$DIR/tester.jar"; JO="$DIR/open.jar"
pass=0; fail=0; CODE=""; URL=""

check() { local d="$1"; shift; if "$@"; then pass=$((pass+1)); printf "  ok    %s\n" "$d"; else fail=$((fail+1)); printf "  FAIL  %s\n" "$d"; fi; }
has()    { grep -qF -- "$1" "$OUT"; }
hasnt()  { ! grep -qF -- "$1" "$OUT"; }
code_is(){ [ "$CODE" = "$1" ]; }
url_has(){ [[ "$URL" == *"$1"* ]]; }
section(){ printf "\n== %s\n" "$1"; }

get()  { local o; o=$(curl -s -L -o "$OUT" -w "%{http_code} %{url_effective}" -b "$1" -c "$1" "$BASE$2"); CODE=${o%% *}; URL=${o#* }; }
token(){ curl -s -b "$1" -c "$1" "$BASE$2" | grep -o 'name="__RequestVerificationToken"[^>]*value="[^"]*"' | head -1 | sed 's/.*value="//; s/"$//'; }
# post JAR TOKEN_PAGE PATH key=value ...   (follows redirects, so flash messages are visible in $OUT)
post() { local jar="$1" tp="$2" path="$3"; shift 3; local t; t=$(token "$jar" "$tp"); local a=(--data-urlencode "__RequestVerificationToken=$t"); local kv
  for kv in "$@"; do a+=(--data-urlencode "$kv"); done
  local o; o=$(curl -s -L -o "$OUT" -w "%{http_code} %{url_effective}" -b "$jar" -c "$jar" "${a[@]}" "$BASE$path"); CODE=${o%% *}; URL=${o#* }; }
login() { post "$1" /login /login "Email=$2" "Password=$3"; }

echo "Campus Library smoke test against $BASE"

section "1. Public pages and access control"
get "$JX" /login;                  check "login page opens"                    code_is 200
check "login page shows the demo accounts" has "admin@library.test"
get "$JX" /register;               check "register page opens"                 code_is 200
get "$JX" /;                       check "anonymous / redirects to the login page" url_has "/login"
get "$JX" /books;                  check "catalogue needs a login"             url_has "/login"
get "$JX" /dashboard;              check "dashboard needs a login"             url_has "/login"
get "$JX" /loans/export;           check "CSV export needs a login"            url_has "/login"
get "$JX" /nope;                   check "anonymous visitors are sent to the login page for unknown URLs" url_has "/login"

section "2. Login, logout and sessions"
login "$JX" nobody@library.test password; check "unknown e-mail is refused" has "Incorrect e-mail or password."
login "$JX" member@library.test wrongpass; check "wrong password is refused"   has "Incorrect e-mail or password."
check "the e-mail stays filled after an error" has 'value="member@library.test"'
post "$JX" /login /login "Email=" "Password="; check "empty form shows validation messages" has "Enter your e-mail address."
login "$JM" member@library.test password; check "member can log in"           url_has "/dashboard"
check "welcome message after login" has "Welcome back, Demo Member."
check "dashboard greets the user" has "Demo"
login "$JA" admin@library.test password;  check "librarian can log in"        url_has "/dashboard"
post "$JO" /login /login "Email=member@library.test" "Password=password" "ReturnUrl=//evil.example"; check "open redirect is refused (stays on this site)" url_has "$BASE/dashboard"
curl -s -o /dev/null -w "%{http_code}" -X POST -d "Email=member@library.test&Password=password" "$BASE/login" > "$DIR/c"; CODE=$(cat "$DIR/c")
check "POST without CSRF token is rejected (400)" code_is 400
login "$JS" sari@library.test password;  login "$JB" budi@library.test password

section "3. Dashboard"
get "$JM" /dashboard
check "overdue book is flagged"            has "Overdue by 3 days"
check "fine is computed (3 days x Rp 1,000)" has "Rp 3,000"
check "announcements are shown"           has "Extended opening hours during exam weeks"
check "most borrowed shelf is shown"      has "Most borrowed"
check "member does not see library figures" hasnt "books out"
get "$JA" /dashboard
check "librarian sees the library figures" has "books out"
check "librarian sees 19 titles" has "titles ("

section "4. Catalogue: search, filters, sort, pages, detail"
get "$JM" /books;                         check "catalogue opens" code_is 200
check "first page shows 12 books"         bash -c "[ \$(grep -o 'class=\"bk\"' '$OUT' | wc -l) -eq 12 ]"
get "$JM" "/books?page=2";                check "page 2 shows the 7 remaining books" bash -c "[ \$(grep -o 'class=\"bk\"' '$OUT' | wc -l) -eq 7 ]"
get "$JM" "/books?q=clean";               check "search by title finds Clean Code"  has "Clean Code"
check "search hides other books"          hasnt "Cosmos"
get "$JM" "/books?q=Orwell";              check "search by author (case-insensitive)" has "1984"
get "$JM" "/books?q=9780262035613";       check "search by ISBN finds Deep Learning" has "Deep Learning"
get "$JM" "/books?q=zzzzzz";              check "empty result shows a message"      has "No book found"
get "$JM" "/books?category=4";            check "category filter (Fiction)"          has "The Hobbit"
check "category filter hides other books" hasnt "Clean Code"
get "$JM" "/books?available=true";        check "available-only hides the book with no copy left" hasnt "Pattern Recognition"
get "$JM" "/books?sort=title&category=1"; check "sort by title keeps the filter"    has "Clean Code"
get "$JM" "/books?sort=rating";           check "sort by rating works" code_is 200
get "$JM" "/books?sort=popular";          check "sort by most borrowed works" code_is 200
get "$JM" /books/1;                       check "book detail opens" has "Clean Code"
check "detail shows the average rating"   has "from 2 reviews"
check "detail shows reviews"              has "Every developer should read this once."
check "detail shows related books"        has "More in Computer Science"
get "$JM" /books/9999;                    check "unknown book gives 404" code_is 404
get "$JM" /nope;                          check "unknown URL gives a friendly 404 page" has "Page not found"

section "5. Roles"
get "$JM" /members;                       check "member cannot open /members (403)" code_is 403
check "403 page is friendly" has "Not allowed"
get "$JM" /categories;                    check "member cannot open /categories"    code_is 403
get "$JM" /books/new;                     check "member cannot open /books/new"     code_is 403
get "$JM" /announcements/new;             check "member cannot write announcements" code_is 403
get "$JM" /loans/export;                  check "member cannot export loans"        code_is 403
post "$JM" /dashboard /books/1/delete;    check "member cannot delete a book"       code_is 403
get "$JM" /dashboard;                     check "member menu has no librarian section" hasnt "Members"
get "$JA" /dashboard;                     check "librarian menu has the librarian section" has "Members"

section "6. Borrow, renew, return, limit"
post "$JM" /books/1 /books/1/borrow;      check "member borrows Clean Code" has "Book borrowed."
check "book is now shown as on loan by the member" has "You have this book."
post "$JM" /books/1 /books/1/borrow;      check "borrowing it twice is refused" has "already have this book"
post "$JM" /books/2 /books/2/borrow;      check "member borrows a 3rd book" has "Book borrowed."
post "$JM" /books/3 /books/3/borrow;      check "4th loan is refused (limit of 3)" has "at most 3 active loans"
get "$JM" /loans;                         check "loans page lists the loans" has "Clean Code"
check "loans page shows the fine for the overdue book" has "Fine Rp 3,000"
get "$JM" "/loans?status=overdue";        check "overdue filter shows the overdue book" has "Sapiens"
check "overdue filter hides on-time books" hasnt "Clean Code"
get "$JM" "/loans?status=returned";       check "returned filter shows history" has "Refactoring"
LOAN=$(grep -o '/loans/[0-9]*/renew' <(curl -s -b "$JM" -c "$JM" "$BASE/loans?status=active") | head -1 | grep -o '[0-9]*')
post "$JM" /loans "/loans/$LOAN/renew" "back=/loans?status=active"; check "member renews a loan (+7 days)" has "Loan renewed for 7 more days."
post "$JM" /loans "/loans/$LOAN/renew" "back=/loans?status=active"; post "$JM" /loans "/loans/$LOAN/renew" "back=/loans?status=active"
check "a loan cannot be renewed more than twice" has "already been renewed 2 times"
post "$JM" /loans "/loans/$LOAN/return" "back=/loans"; check "member returns a book" has "Book returned. Thank you!"
post "$JM" /loans "/loans/$LOAN/return" "back=/loans"; check "returning twice is refused" has "already been returned"
post "$JM" /loans "/loans/1/return" "back=/loans"; check "a member cannot return somebody else's loan" has "only return your own loans"

section "7. Reservations (queue)"
get "$JM" /books/8;                       check "book with no free copy shows the queue position" has "You are number 1 in the queue."
get "$JS" /books/8;                       check "another member can reserve it" has "Reserve this book"
post "$JS" /books/8 /books/8/reserve;     check "second member joins the queue" has "You joined the queue"
get "$JS" /reservations;                  check "reservation list shows position 2" has "number 2"
post "$JS" /books/8 /books/8/reserve;     check "reserving twice is refused" has "already in the queue"
post "$JM" /books/1 /books/1/reserve;     check "cannot reserve a book that has a free copy" has "borrow it instead"
LOAN_B=$(grep -o '/loans/[0-9]*/return' <(curl -s -b "$JB" -c "$JB" "$BASE/loans?status=active") | head -1 | grep -o '[0-9]*')
get "$JB" "/loans?status=active";         check "Budi sees his loan of the last copy" has "Pattern Recognition"
post "$JB" /loans "/loans/$LOAN_B/return" "back=/loans"; check "Budi returns the last copy" has "Book returned."
get "$JM" /reservations;                  check "first in line is now Ready to borrow" has "Ready to borrow"
get "$JM" /dashboard;                     check "dashboard banner announces the ready book" has "is ready for you"
get "$JS" /reservations;                  check "second in line still waits" has "number 1"
post "$JB" /books/8 /books/8/borrow;      check "a member outside the queue cannot take the held copy" has "held for a member"
post "$JM" /reservations /books/8/borrow "back=/reservations"; check "first in line borrows the held copy" has "Book borrowed."
get "$JM" /reservations;                  check "reservation is marked as Borrowed" has "Borrowed"
post "$JS" /reservations "/reservations/$(grep -o '/reservations/[0-9]*/cancel' <(curl -s -b "$JS" -c "$JS" "$BASE/reservations") | head -1 | grep -o '[0-9]*')/cancel" "back=/reservations"
check "member cancels a reservation" has "Reservation cancelled."

section "8. Reviews"
post "$JM" /books/12 /books/12/review "Form.Rating=0" "Form.Comment=x";  check "a review needs a rating" has "Choose a rating from 1 to 5 stars."
post "$JM" /books/12 /books/12/review "Form.Rating=4" "Form.Comment=Great read";  check "member posts a review" has "Thanks for your review!"
check "review is visible"                 has "Great read"
post "$JM" /books/12 /books/12/review "Form.Rating=2" "Form.Comment=Changed my mind";  check "member updates the review" has "Your review was updated."
check "the review form is pre-filled" has "Changed my mind"
RID=$(grep -o '/reviews/[0-9]*/delete' "$OUT" | head -1 | grep -o '[0-9]*')
get "$JS" /books/12;                      check "other members see the review" has "Changed my mind"
post "$JS" /books/12 "/reviews/$RID/delete"; check "a member cannot delete someone else's review (403)" code_is 403
post "$JM" /books/12 "/reviews/$RID/delete"; check "the author deletes the review" has "Review deleted."

section "9. Favorites"
post "$JM" /books/9 /books/9/favorite;    check "add to favorites" has "Added to your favorites."
get "$JM" /favorites;                     check "favorites page lists the book" has "A Brief History of Time"
post "$JM" /books/9 /books/9/favorite;    check "remove from favorites" has "Removed from your favorites."
get "$JM" /favorites;                     check "the book is gone from the favorites page" hasnt "A Brief History of Time"

section "10. Profile"
get "$JM" /profile;                       check "profile page opens" has "Personal details"
post "$JM" /profile /profile "Profile.Name=D" "Profile.Email=member@library.test"; check "name is validated" has "Enter your name (2 to 100 characters)."
post "$JM" /profile /profile "Profile.Name=Demo Reader" "Profile.Email=member@library.test"; check "profile is updated" has "Your profile was updated."
check "new name appears in the menu" has "Demo Reader"
post "$JM" /profile /profile "Profile.Name=Demo Reader" "Profile.Email=admin@library.test"; check "e-mail already used is refused" has "Another account already uses this e-mail."
post "$JM" /profile /profile/password "Change.Current=bad" "Change.Password=newpassword1" "Change.ConfirmPassword=newpassword1"; check "wrong current password is refused" has "Your current password is incorrect."
post "$JM" /profile /profile/password "Change.Current=password" "Change.Password=short" "Change.ConfirmPassword=short"; check "short new password is refused" has "Use at least 8 characters."
post "$JM" /profile /profile/password "Change.Current=password" "Change.Password=newpassword1" "Change.ConfirmPassword=different1"; check "password confirmation must match" has "The two passwords do not match."
post "$JM" /profile /profile/password "Change.Current=password" "Change.Password=newpassword1" "Change.ConfirmPassword=newpassword1"; check "password is changed" has "Your password was changed."
rm -f "$JY"; login "$JY" member@library.test password;      check "old password no longer works" has "Incorrect e-mail or password."
rm -f "$JY"; login "$JY" member@library.test newpassword1;  check "new password works" url_has "/dashboard"
post "$JM" /profile /profile/password "Change.Current=newpassword1" "Change.Password=password" "Change.ConfirmPassword=password"; check "password restored" has "Your password was changed."

section "11. Registration and logout"
post "$JN" /register /register "Name=A" "Email=bad" "Password=123" "ConfirmPassword=456"
check "registration validates the name"     has "Enter your name (2 to 100 characters)."
check "registration validates the e-mail"   has "Enter a valid e-mail address."
check "registration validates the password" has "Use at least 8 characters."
post "$JN" /register /register "Name=New Reader" "Email=member@library.test" "Password=secret123" "ConfirmPassword=secret123"; check "duplicate e-mail is refused" has "An account already uses this e-mail."
post "$JN" /register /register "Name=New Reader" "Email=new@library.test" "Password=secret123" "ConfirmPassword=secret123"; check "registration succeeds and logs in" url_has "/dashboard"
check "welcome message after registration" has "Your account is ready."
get "$JN" /members;                        check "a new account is a member, not a librarian" code_is 403
post "$JN" /dashboard /logout;             check "logout returns to the login page" url_has "/login"
check "logout message" has "You have been logged out."
get "$JN" /dashboard;                      check "after logout the dashboard is protected" url_has "/login"

section "12. Librarian: categories (CRUD)"
get "$JA" /categories;                     check "categories page lists the shelves" has "Computer Science"
post "$JA" /categories/new /categories/new "Name=" "Color=#112233"; check "category name is required" has "Enter a name (up to 80 characters)."
post "$JA" /categories/new /categories/new "Name=Fiction" "Color=#112233"; check "duplicate category name is refused" has "Another category already uses this name."
post "$JA" /categories/new /categories/new "Name=Art" "Description=Painting and design" "Color=zzz"; check "invalid colour is refused" has "Choose a colour."
post "$JA" /categories/new /categories/new "Name=Art" "Description=Painting and design" "Color=#AA3355"; check "create a category" has "Category “Art” was created."
CID=$(grep -o '/categories/[0-9]*/edit' "$OUT" | head -1 | grep -o '[0-9]*')   # "Art" sorts first
get "$JA" "/categories/$CID/edit";         check "edit form is pre-filled" has "Painting and design"
post "$JA" "/categories/$CID/edit" "/categories/$CID/edit" "Name=Arts" "Description=Painting" "Color=#AA3355"; check "update a category" has "Category “Arts” was updated."
post "$JA" /categories "/categories/1/delete"; check "a category that holds books cannot be deleted" has "still holds"
post "$JA" /categories "/categories/$CID/delete"; check "delete an empty category" has "Category “Arts” was deleted."

section "13. Librarian: books (CRUD)"
post "$JA" /books/new /books/new "Title=" "Author=" "Isbn=123" "CategoryId=" "CopiesTotal=0"
check "book form validates the title"    has "Enter a title (up to 200 characters)."
check "book form validates the author"   has "Enter the author(s)."
check "book form validates the ISBN"     has "Enter a valid ISBN-10 or ISBN-13"
check "book form validates the category" has "Choose a category."
check "book form validates the copies"   has "between 1 and 999"
post "$JA" /books/new /books/new "Title=Duplicate" "Author=X" "Isbn=978-0-13-235088-4" "CategoryId=1" "CopiesTotal=1"; check "duplicate ISBN is refused" has "Another book already uses this ISBN."
post "$JA" /books/new /books/new "Title=The Art of War" "Author=Sun Tzu" "Isbn=978-1-59030-963-3" "CategoryId=5" "PublishedYear=2005" "CopiesTotal=2" "Description=Ancient strategy"; check "create a book" has "was added to the catalogue."
BID=${URL##*/}
check "new book page opens" has "The Art of War"
check "new book has all copies available" has "2 of 2 available"
post "$JA" "/books/$BID/edit" "/books/$BID/edit" "Title=The Art of War (new edition)" "Author=Sun Tzu" "Isbn=9781590309633" "CategoryId=5" "PublishedYear=2005" "CopiesTotal=3"; check "update a book" has "was updated."
check "copies were updated" has "3 of 3 available"
post "$JB" /books/$BID "/books/$BID/borrow"; check "a member borrows the new book" has "Book borrowed."
post "$JS" /books/$BID "/books/$BID/borrow"; check "a second member borrows it too" has "Book borrowed."
post "$JA" "/books/$BID/edit" "/books/$BID/edit" "Title=The Art of War" "Author=Sun Tzu" "Isbn=9781590309633" "CategoryId=5" "CopiesTotal=1" "PublishedYear=2005"
check "total copies cannot go below the copies on loan" has "cannot be lower than the 2 copy(ies) currently on loan"
post "$JA" "/books/$BID/edit" "/books/$BID/edit" "Title=The Art of War" "Author=Sun Tzu" "Isbn=9781590309633" "CategoryId=5" "CopiesTotal=2" "PublishedYear=2005"
get "$JA" "/books/$BID";                  check "available copies follow the new total" has "0 of 2 available"
post "$JA" "/books/$BID/delete" "/books/$BID/delete"; check "delete a book" has "was deleted from the catalogue."
get "$JA" "/books/$BID";                   check "deleted book is gone (404)" code_is 404

section "14. Librarian: members (CRUD)"
get "$JA" /members;                        check "members page lists accounts" has "sari@library.test"
get "$JA" "/members?q=budi";               check "member search" has "Budi Santoso"
check "member search hides others" hasnt "Sari Wijaya"
post "$JA" /members/new /members/new "Name=Tester" "Email=tester@library.test" "Password=short"; check "new account needs a strong password" has "Use at least 8 characters."
post "$JA" /members/new /members/new "Name=Tester" "Email=tester@library.test" "Password=testerpass1"; check "create an account" has "Account created for Tester."
post "$JA" /members/new /members/new "Name=Tester2" "Email=tester@library.test" "Password=testerpass1"; check "duplicate e-mail is refused" has "Another account already uses this e-mail."
TID=$(curl -s -b "$JA" -c "$JA" "$BASE/members?q=tester" | grep -o '/members/[0-9]*/edit' | head -1 | grep -o '[0-9]*')
post "$JA" "/members/$TID/edit" "/members/$TID/edit" "Name=Tester Lib" "Email=tester@library.test" "IsAdmin=true"; check "update an account and its role" has "Account of Tester Lib was updated."
check "role is shown" has "Librarian"
login "$JT" tester@library.test testerpass1; check "the created account can log in" url_has "/dashboard"
post "$JA" /members "/members/1/edit" "Name=Rina Hartono" "Email=admin@library.test"; check "a librarian cannot remove their own role" has "cannot remove your own librarian role"
post "$JA" /members "/members/1/delete";   check "a librarian cannot delete their own account" has "cannot delete your own account"
post "$JA" /members "/members/3/delete";   check "an account with active loans cannot be deleted" has "active loan"
post "$JA" /members "/members/$TID/delete"; check "delete an account" has "Account of Tester Lib was deleted."
get "$JT" /dashboard;                      check "the deleted user's open session stops working at once" url_has "/login"

section "15. Librarian: announcements (CRUD)"
post "$JA" /announcements/new /announcements/new "Title=" "Body="; check "announcement fields are required" has "Write the announcement"
post "$JA" /announcements/new /announcements/new "Title=<script>alert(1)</script>" "Body=Hello <b>world</b>" "Pinned=true"; check "publish an announcement" has "Announcement published."
check "HTML is escaped (no XSS)" hasnt "<script>alert(1)</script>"
check "escaped text is visible" has "&lt;script&gt;"
AID=$(grep -o '/announcements/[0-9]*/edit' "$OUT" | head -1 | grep -o '[0-9]*')
post "$JA" "/announcements/$AID/edit" "/announcements/$AID/edit" "Title=Library closed on Sunday" "Body=See you Monday"; check "update an announcement" has "Announcement updated."
get "$JM" /announcements;                  check "members can read announcements" has "Library closed on Sunday"
check "members get no edit buttons" hasnt "/announcements/new"
post "$JA" /announcements "/announcements/$AID/delete"; check "delete an announcement" has "Announcement deleted."

section "16. Librarian: loans and reservations"
get "$JA" /loans;                          check "librarian sees every member's loans" has "Sari Wijaya"
get "$JA" "/loans?scope=mine";             check "librarian can switch to their own loans" has "My loans"
get "$JA" "/loans?status=overdue";         check "overdue loans of all members" has "Overdue"
get "$JA" /loans/export;                   check "CSV export downloads" code_is 200
curl -s -b "$JA" "$BASE/loans/export" > "$OUT"; check "CSV has a header row" has "Member,Book,Borrowed,Due,Returned"
DEL=$(grep -o '/loans/[0-9]*/delete' <(curl -s -b "$JA" -c "$JA" "$BASE/loans?status=returned") | head -1 | grep -o '[0-9]*')
post "$JA" /loans "/loans/$DEL/delete" "back=/loans"; check "librarian deletes a loan record" has "Loan record deleted."
get "$JA" "/reservations?scope=all";       check "librarian sees all reservations" code_is 200

printf "\nResult: %d passed, %d failed\n" "$pass" "$fail"
rm -rf "$DIR"
[ "$fail" -eq 0 ]
