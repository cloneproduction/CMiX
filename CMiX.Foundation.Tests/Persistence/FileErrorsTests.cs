// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Persistence;
using Xunit;

namespace CMiX.Foundation.Tests.Persistence;

public class FileErrorsTests
{
    public static TheoryData<Exception, bool> Errors => new()
    {
        { new IOException(), true },
        { new FileNotFoundException(), true },
        { new UnauthorizedAccessException(), true },
        { new NotSupportedException(), true },
        { new ArgumentException(), true },
        { new InvalidOperationException(), false },
        { new NullReferenceException(), false },
    };

    [Theory]
    [MemberData(nameof(Errors))]
    public void IsFileError_AnError_IsTrueOnlyForAFile(Exception error, bool isFileError)
    {
        Assert.Equal(isFileError, FileErrors.IsFileError(error));
    }
}
