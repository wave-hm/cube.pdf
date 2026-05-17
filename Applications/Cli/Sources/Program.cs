/* ------------------------------------------------------------------------- */
//
// Copyright (c) CubeSoft, Inc.
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as published
// by the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;
using System.Reflection;
using System.Text;

/* ------------------------------------------------------------------------- */
///
/// Program
///
/// <summary>
/// Provides the entry point of cubepdf-cli.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal static class Program
{
    #region Methods

    /* --------------------------------------------------------------------- */
    ///
    /// Main
    ///
    /// <summary>
    /// Executes the command line program.
    /// </summary>
    ///
    /* --------------------------------------------------------------------- */
    private static int Main(string[] args)
    {
        try { return new CommandRunner(Console.Out, Console.Error).Run(args); }
        catch (CliException err)
        {
            if (!string.IsNullOrEmpty(err.Message)) Console.Error.WriteLine($"cubepdf-cli: {err.Message}");
            return (int)err.Code;
        }
        catch (Exception err)
        {
            Console.Error.WriteLine($"cubepdf-cli: {Format(err)}");
            return (int)ExitCode.PdfProcessingError;
        }
    }

    #endregion

    #region Implementations

    /* --------------------------------------------------------------------- */
    private static string Format(Exception err)
    {
        var dest = new StringBuilder();
        for (var e = err; e != null; e = e.InnerException)
        {
            if (dest.Length > 0) dest.Append(" -> ");
            dest.Append(e.GetType().Name);
            dest.Append(": ");
            dest.Append(e.Message);

            if (e is ReflectionTypeLoadException rtle)
            {
                foreach (var le in rtle.LoaderExceptions)
                {
                    dest.Append(" -> ");
                    dest.Append(le.GetType().Name);
                    dest.Append(": ");
                    dest.Append(le.Message);
                }
            }
        }
        return dest.ToString();
    }

    #endregion
}
