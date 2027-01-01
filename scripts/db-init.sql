-- Local development only. These passwords are not secrets: the database listens on 127.0.0.1.
-- nodbill_owner creates tables. nodbill_app runs the API and is held to row-level security.
CREATE ROLE nodbill_owner LOGIN CREATEDB PASSWORD 'nodbill_local_only';
CREATE ROLE nodbill_app LOGIN NOBYPASSRLS PASSWORD 'nodbill_local_only';
CREATE DATABASE nodbill_db OWNER nodbill_owner;
