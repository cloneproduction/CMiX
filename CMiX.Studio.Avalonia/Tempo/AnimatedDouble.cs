// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using CMiX.Core.Tempo;

namespace CMiX.Studio.Avalonia.Tempo;

public class AnimatedDouble : IAnimatedDouble, INotifyPropertyChanged
{
    private static readonly PropertyChangedEventArgs AnimationPositionChangedArgs = new(nameof(AnimationPosition));
    private static readonly PropertyChangedEventArgs PhaseChangedArgs = new(nameof(Phase));
    private static readonly PropertyChangedEventArgs ElapsedMillisecondsChangedArgs = new(nameof(ElapsedMilliseconds));
    private static readonly PropertyChangedEventArgs ResyncMillisecondsChangedArgs = new(nameof(ResyncMilliseconds));
    private static readonly PropertyChangedEventArgs IsEngineBeatLostChangedArgs = new(nameof(IsEngineBeatLost));

    public AnimatedDouble(double period)
    {
        Period = period;
    }

    public double Period { get; }

    private double _resyncMilliseconds;
    public double ResyncMilliseconds
    {
        get => _resyncMilliseconds;
        set
        {
            if (_resyncMilliseconds == value)
                return;

            _resyncMilliseconds = value;
            _propertyChanged?.Invoke(this, ResyncMillisecondsChangedArgs);
        }
    }

    private bool _isEngineBeatLost;
    public bool IsEngineBeatLost
    {
        get => _isEngineBeatLost;
        set
        {
            if (_isEngineBeatLost == value)
                return;

            _isEngineBeatLost = value;
            _propertyChanged?.Invoke(this, IsEngineBeatLostChangedArgs);
        }
    }

    public int Loops { get; private set; }

    private double _animationPosition;
    public double AnimationPosition
    {
        get => _animationPosition;
        set
        {
            if (_animationPosition == value)
                return;

            _animationPosition = value;
            _positionChanged?.Invoke(this, EventArgs.Empty);
            _propertyChanged?.Invoke(this, AnimationPositionChangedArgs);
        }
    }

    private double _phase;
    public double Phase
    {
        get => _phase;
        private set
        {
            if (_phase == value)
                return;

            _phase = value;
            _propertyChanged?.Invoke(this, PhaseChangedArgs);
        }
    }

    private double _elapsedMilliseconds;
    public double ElapsedMilliseconds
    {
        get => _elapsedMilliseconds;
        private set
        {
            if (_elapsedMilliseconds == value)
                return;

            _elapsedMilliseconds = value;
            _propertyChanged?.Invoke(this, ElapsedMillisecondsChangedArgs);
        }
    }

    // Sets the whole loops, the phase, the pulse and the time. The loops come first and the time comes last,
    // so a reader of the pulse or the time reads the loops and the phase of the same tick. A period of zero or less sets only the time.
    public void Tick(double clockMilliseconds, double loops)
    {
        if (Period > 0)
        {
            var wholeLoops = Math.Floor(loops);
            var frac = loops - wholeLoops;
            Loops = (int)wholeLoops;
            Phase = frac;
            AnimationPosition = (1 - frac) * (1 - frac);
        }
        ElapsedMilliseconds = clockMilliseconds;
    }

    private EventHandler? _positionChanged;
    private PropertyChangedEventHandler? _propertyChanged;
    private int _observerCount;

    public event EventHandler? PositionChanged
    {
        add
        {
            _positionChanged += value;
            if (CountsAsObserver(value))
                AddObserver();
        }
        remove
        {
            _positionChanged -= value;
            if (CountsAsObserver(value))
                RemoveObserver();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged
    {
        add
        {
            _propertyChanged += value;
            AddObserver();
        }
        remove
        {
            _propertyChanged -= value;
            RemoveObserver();
        }
    }

    public bool IsObserved => _observerCount > 0;
    public event EventHandler? ObservationStarted;

    private static bool CountsAsObserver(EventHandler? handler) => handler?.Target is not MasterBeat;

    private void AddObserver()
    {
        _observerCount++;
        if (_observerCount == 1)
            ObservationStarted?.Invoke(this, EventArgs.Empty);
    }

    private void RemoveObserver()
    {
        if (_observerCount > 0)
            _observerCount--;
    }
}
