using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Resort
{
    /// <summary>The resort's name and the file-safe slug derived from it (resort-identity spec, design §1).</summary>
    public sealed class ResortIdentity : IEquatable<ResortIdentity>
    {
        public ResortIdentity(string name, string slug)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Slug = slug ?? throw new ArgumentNullException(nameof(slug));
        }

        public string Name { get; }

        public string Slug { get; }

        /// <summary>"New Resort", with its slug made unique among <paramref name="takenSlugs"/>.</summary>
        public static ResortIdentity NewGame(IReadOnlyCollection<string> takenSlugs) =>
            new ResortIdentity(ResortName.Default, ResortSlug.MakeUnique(ResortSlug.From(ResortName.Default), takenSlugs, null));

        public bool Equals(ResortIdentity other) => other != null && Name == other.Name && Slug == other.Slug;

        public override bool Equals(object obj) => Equals(obj as ResortIdentity);

        public override int GetHashCode() => (Name.GetHashCode() * 397) ^ Slug.GetHashCode();

        public override string ToString() => $"{Name} ({Slug})";
    }

    /// <summary>Raised when a rename changed the name or the slug.</summary>
    public readonly struct ResortRenamed
    {
        public ResortRenamed(ResortIdentity previous, ResortIdentity current)
        {
            Previous = previous;
            Current = current;
        }

        public ResortIdentity Previous { get; }

        public ResortIdentity Current { get; }
    }

    public enum ResortRenameOutcome
    {
        Renamed,
        Unchanged,
        Invalid,
    }

    /// <summary>What <c>GameSession.Rename</c> did; <see cref="Issue"/> says why an invalid name was refused.</summary>
    public readonly struct ResortRenameResult
    {
        public ResortRenameResult(ResortRenameOutcome outcome, ResortNameIssue issue = ResortNameIssue.Ok)
        {
            Outcome = outcome;
            Issue = issue;
        }

        public ResortRenameOutcome Outcome { get; }

        public ResortNameIssue Issue { get; }

        public static ResortRenameResult Renamed => new ResortRenameResult(ResortRenameOutcome.Renamed);

        public static ResortRenameResult Unchanged => new ResortRenameResult(ResortRenameOutcome.Unchanged);

        public static ResortRenameResult Invalid(ResortNameIssue issue) => new ResortRenameResult(ResortRenameOutcome.Invalid, issue);
    }
}
