# PostgreSQL Initialization

Place optional `.sql` or executable initialization scripts in this directory.
The Docker Compose `postgres` service mounts it into `/docker-entrypoint-initdb.d`
and runs those scripts only when the persistent PostgreSQL volume is created for
the first time.

