# Document File Replacement Path Fix

## Problem
When replacing a document file, the system was creating a new path structure instead of maintaining the original document's directory structure. For example:
- Original path: `uploads\documents\projects\dao-1756733023705\original_file.pdf`
- Incorrect replacement path: `uploads\documents\documents\dao-1756733023705\dummy_1756894683_c906d85b.pdf`
- Correct replacement path: `uploads\documents\projects\dao-1756733023705\dummy_1756894683_c906d85b.pdf`

## Root Cause
The issue was in the `ReplaceDocumentFileAsync` method in `DocumentManagementService.cs`. The method was generating a directory path based solely on the document's `DocumentableId` property rather than preserving the original directory structure from the existing document's URL.

## Solution
The fix involved modifying the `ReplaceDocumentFileAsync` method to:

1. Extract the directory path from the existing document's URL using a new `ExtractDirectoryPathFromUrl` method
2. Use this extracted path when storing the new file to maintain the same directory structure
3. Provide a fallback to the original behavior using `DocumentableId` if path extraction fails

## Changes Made

### 1. Modified ReplaceDocumentFileAsync Method
- Changed from using a hardcoded directory path based on `DocumentableId` to extracting the path from the existing document URL
- Added call to new `ExtractDirectoryPathFromUrl` method

### 2. Added ExtractDirectoryPathFromUrl Method
This new method:
- Takes the existing document URL and documentable ID as parameters
- Extracts the directory path portion from the URL
- Maintains backward compatibility with a fallback to the original approach

```csharp
private string ExtractDirectoryPathFromUrl(string documentUrl, string documentableId)
{
    try
    {
        // Remove the leading slash if present
        var cleanUrl = documentUrl.TrimStart('/');
        
        // Check if it follows the expected pattern uploads/documents/{path}
        if (cleanUrl.StartsWith("uploads/documents/", StringComparison.OrdinalIgnoreCase))
        {
            var pathAfterDocuments = cleanUrl.Substring("uploads/documents/".Length);
            
            // If there's a filename at the end, remove it to get just the directory path
            if (pathAfterDocuments.Contains('/'))
            {
                var lastSlashIndex = pathAfterDocuments.LastIndexOf('/');
                var directoryPath = pathAfterDocuments.Substring(0, lastSlashIndex);
                return directoryPath;
            }
            else
            {
                // If there's no slash after documents, it might be in the root documents folder
                // In this case, we'll use just the documentableId to create a proper structure
                // Fix: Don't prepend "documents/" to avoid duplicate "documents/documents" path
                return documentableId;
            }
        }
        
        // Fallback to using the documentable ID if we can't extract a proper path
        // Fix: Don't prepend "documents/" to avoid duplicate "documents/documents" path
        _logger.LogWarning("Could not extract directory path from URL: {DocumentUrl}. Using DocumentableId instead.", documentUrl);
        return documentableId;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error extracting directory path from URL: {DocumentUrl}. Using DocumentableId instead.", documentUrl);
        // Fallback to using the documentable ID
        // Fix: Don't prepend "documents/" to avoid duplicate "documents/documents" path
        return documentableId;
    }
}
```

## Expected Result
With these changes, document file replacements will now:
1. Maintain the original directory structure from the existing document
2. Preserve the correct path hierarchy (e.g., `projects/dao-1756733023705`)
3. Continue to work with the existing fallback behavior for backward compatibility

## Testing
To verify the fix:
1. Upload a document that gets stored in a specific directory structure
2. Replace the document file using the replace endpoint
3. Verify that the new file is stored in the same directory as the original
4. Confirm that the document URL in the database reflects the correct path

This fix ensures that document file replacements maintain the same organizational structure as the original documents, preventing path inconsistencies in the file system.