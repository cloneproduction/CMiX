// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

public class PreviewReceiversTests
{
    [AvaloniaFact]
    public void ReceiverOf_OneSenderTwice_GivesOneReceiver()
    {
        var receivers = TestServiceProviderFactory.Create().GetRequiredService<PreviewReceivers>();

        var first = receivers.ReceiverOf("CMiX Output 1");
        var second = receivers.ReceiverOf("CMiX Output 1");

        Assert.Same(first, second);
        Assert.Equal("CMiX Output 1", first.SenderName);
    }

    [AvaloniaFact]
    public void ReceiverOf_TwoSenders_GivesTwoReceivers()
    {
        var receivers = TestServiceProviderFactory.Create().GetRequiredService<PreviewReceivers>();

        var preview = receivers.ReceiverOf("CMiX Preview");
        var output = receivers.ReceiverOf("CMiX Output 1");

        Assert.NotSame(preview, output);
        Assert.Equal("CMiX Preview", preview.SenderName);
    }
}
