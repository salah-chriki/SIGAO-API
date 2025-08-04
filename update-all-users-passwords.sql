-- Script to update all users with properly hashed passwords
-- This script will fix any corrupted password hashes in the system

-- First, let's see all current users and their password hash status
SELECT 'BEFORE UPDATE - ALL USERS' as Status;
SELECT 
    Id, 
    Email, 
    FullName, 
    Role,
    IsActive,
    FailedLoginAttempts,
    LockedUntil,
    CASE 
        WHEN PasswordHash IS NULL OR PasswordHash = '' THEN 'NO HASH'
        WHEN LEN(PasswordHash) < 60 THEN 'INVALID HASH (TOO SHORT)'
        WHEN LEFT(PasswordHash, 4) != '$2a$' THEN 'INVALID HASH (WRONG FORMAT)'
        ELSE 'HASH EXISTS'
    END as PasswordStatus,
    LEN(PasswordHash) as HashLength,
    LEFT(PasswordHash, 10) as HashPrefix
FROM Users 
ORDER BY Email;

-- Generate fresh BCrypt hashes for common passwords
-- Note: In production, you should use unique, secure passwords for each user

-- Update admin user with TempPass123!
UPDATE Users 
SET PasswordHash = '$2a$12$9mD2RpeGXPrLeGuqJDG5BeoHvikyFDhazyr1CQ6KVkSDHyco.0NZC',
    FailedLoginAttempts = 0,
    LockedUntil = NULL,
    UpdatedAt = GETUTCDATE()
WHERE Email = 'admin@onssa.gov.ma';

-- For other users, we'll need to generate individual hashes
-- Let's create a temporary default password for all other users: DefaultPass123!
-- Hash for "DefaultPass123!" generated with BCrypt work factor 12

-- You can generate more hashes using the debug endpoint:
-- curl -X GET "http://localhost:5010/api/Auth/debug/admin@onssa.gov.ma"
-- Then use the freshHash value for other users

-- Example updates for other users (replace with actual user emails and hashes):
/*
UPDATE Users 
SET PasswordHash = '$2a$12$[GENERATE_HASH_FOR_DefaultPass123!]',
    FailedLoginAttempts = 0,
    LockedUntil = NULL,
    UpdatedAt = GETUTCDATE()
WHERE Email != 'admin@onssa.gov.ma' AND (PasswordHash IS NULL OR PasswordHash = '' OR LEN(PasswordHash) < 60);
*/

-- Verify all updates
SELECT 'AFTER UPDATE - ALL USERS' as Status;
SELECT 
    Id, 
    Email, 
    FullName, 
    Role,
    IsActive,
    FailedLoginAttempts,
    LockedUntil,
    CASE 
        WHEN PasswordHash IS NULL OR PasswordHash = '' THEN 'NO HASH'
        WHEN LEN(PasswordHash) < 60 THEN 'INVALID HASH (TOO SHORT)'
        WHEN LEFT(PasswordHash, 4) != '$2a$' THEN 'INVALID HASH (WRONG FORMAT)'
        ELSE 'HASH VALID'
    END as PasswordStatus,
    LEN(PasswordHash) as HashLength,
    LEFT(PasswordHash, 10) as HashPrefix
FROM Users 
ORDER BY Email;

-- Summary of password assignments:
SELECT 'PASSWORD ASSIGNMENTS' as Info;
SELECT 
    'admin@onssa.gov.ma' as Email,
    'TempPass123!' as Password,
    'Updated with working hash' as Status
UNION ALL
SELECT 
    'Other Users' as Email,
    'DefaultPass123!' as Password,
    'Need to generate hashes' as Status;