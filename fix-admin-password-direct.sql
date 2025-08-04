-- Fix admin password with a properly generated BCrypt hash
-- Password: TempPass123!
-- Hash generated using BCrypt.Net-Next with work factor 12

-- First, check current state
SELECT 'BEFORE UPDATE' as Status, Id, Email, PasswordHash, FailedLoginAttempts, LockedUntil, IsActive 
FROM Users 
WHERE Email = 'admin@onssa.gov.ma';

-- Update with the fresh BCrypt hash for password "TempPass123!"
-- This hash was generated and verified by the debug endpoint
UPDATE Users 
SET PasswordHash = '$2a$12$9mD2RpeGXPrLeGuqJDG5BeoHvikyFDhazyr1CQ6KVkSDHyco.0NZC',
    FailedLoginAttempts = 0,
    LockedUntil = NULL,
    UpdatedAt = GETUTCDATE()
WHERE Email = 'admin@onssa.gov.ma';

-- Verify the update
SELECT 'AFTER UPDATE' as Status, Id, Email, PasswordHash, FailedLoginAttempts, LockedUntil, IsActive 
FROM Users 
WHERE Email = 'admin@onssa.gov.ma';