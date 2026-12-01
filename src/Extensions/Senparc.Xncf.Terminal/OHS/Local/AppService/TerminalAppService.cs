/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: TerminalAppService.cs
    File description: TerminalAppService related implementation

    Created by: Senparc - 20211016

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260717
    Change description: v0.22.0-preview2 Updated module behavior and related support.

    Modified by: Senparc - 20260729
    Change description: v0.22.1-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.22.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.22.14.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.AppServices;
using Senparc.Xncf.Terminal.OHS.PL;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.Terminal.OHS.Local.AppService
{
    public class TerminalAppService : AppServiceBase
    {
        /// <summary>
        /// Initializes the disabled legacy Terminal application service.
        /// </summary>
        /// <param name="serviceProvider">The dependency provider used by the base service.</param>
        public TerminalAppService(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        // Command execution is intentionally disabled. Keep the former implementation
        // below for historical reference until a sandboxed, audited runner exists.
#if false
        #region Run
        private bool CommandFilter(string commandText)
        {
            bool isRes = false;
            List<string> lstWhiteList = new List<string>
            {
                //"ASSOC",          //Displays or modifies file extension associations.
                //"ATTRIB",         //Displays or changes file attributes.
                //"BREAK",          //Sets or clears extended CTRL+C checking.
                //"BCDEDIT",        //Sets properties in boot database to control boot loading.
                //"CACLS",          //Displays or modifies access control lists (ACLs) of files.
                //"CALL",           //Calls one batch program from another.
                "CD",             //Displays the name of or changes the current directory.
                //"CHCP",           //Displays or sets the active code page number.
                "CHDIR",          //Displays the name of or changes the current directory.
                "CHKDSK",         //Checks a disk and displays a status report.
                //"CHKNTFS",        //Displays or modifies the checking of disk at boot time.
                "CLS",            //Clears the screen.
                "CMD",            //Starts a new instance of the Windows command interpreter.
                "COLOR",          //Sets the default console foreground and background colors.
                "COMP",           //Compares the contents of two files or sets of files.
                //"COMPACT",        //Displays or alters the compression of files on NTFS partitions.
                //"CONVERT",        //Converts FAT volumes to NTFS.  You cannot convert the current drive.
                "COPY",           //Copies one or more files to another location.
                "DATE",           //Displays or sets the date.
                //"DEL",            //Deletes one or more files.
                "DIR",            //Displays a list of files and subdirectories in a directory.
                "DISKPART",       //Displays or configures Disk Partition properties.
                //"DOSKEY",         //Edits command lines, recalls Windows commands, and creates macros.
                //"DRIVERQUERY",    //Displays current device driver status and properties.
                "ECHO",           //Displays messages, or turns command echoing on or off.
                //"ENDLOCAL",       //Ends localization of environment changes in a batch file.
                //"ERASE",          //Deletes one or more files.
                "EXIT",           //Quits the CMD.EXE program (command interpreter).
                "FC",             //Compares two files or sets of files, and displays the differences between them.
                "FIND",           //Searches for a text string in a file or files.
                "FINDSTR",        //Searches for strings in files.
                //"FOR",            //Runs a specified command for each file in a set of files.
                //"FORMAT",         //Formats a disk for use with Windows.
                //"FSUTIL",         //Displays or configures the file system properties.
                //"FTYPE",          //Displays or modifies file types used in file extension associations.
                //"GOTO",           //Directs the Windows command interpreter to a labeled line in a batch program.
                "GPRESULT",       //Displays Group Policy information for machine or user.
                "GRAFTABL",       //Enables Windows to display an extended character set in graphics mode.
                "HELP",           //Provides Help information for Windows commands.
                "ICACLS",         //Display, modify, backup, or restore ACLs for files and directories.
                //"IF",             //Performs conditional processing in batch programs.
                //"LABEL",          //Creates, changes, or deletes the volume label of a disk.
                "MD",             //Creates a directory.
                "MKDIR",          //Creates a directory.
                "MKLINK",         //Creates Symbolic Links and Hard Links
                //"MODE",           //Configures a system device.
                "MORE",           //Displays output one screen at a time.
                "MOVE",           //Moves one or more files from one directory to another directory.
                //"OPENFILES",      //Displays files opened by remote users for a file share.
                //"PATH",           //Displays or sets a search path for executable files.
                "PAUSE",          //Suspends processing of a batch file and displays a message.
                //"POPD",           //Restores the previous value of the current directory saved by PUSHD.
                "PRINT",          //Prints a text file.
                "PROMPT",         //Changes the Windows command prompt.
                //"PUSHD",          //Saves the current directory then changes it.
                //"RD",             //Removes a directory.
                "RECOVER",        //Recovers readable information from a bad or defective disk.
                "REM",            //Records comments(remarks) in batch files or CONFIG.SYS.
                "REN",            //Renames a file or files.
                "RENAME",         //Renames a file or files.
                "REPLACE",        //Replaces files.
                //"RMDIR",          //Removes a directory.
                "ROBOCOPY",       //Advanced utility to copy files and directory trees
                //"SET",            //Displays, sets, or removes Windows environment variables.
                //"SETLOCAL",       //Begins localization of environment changes in a batch file.
                //"SC",             //Displays or configures services(background processes).
                //"SCHTASKS",       //Schedules commands and programs to run on a computer.
                //"SHIFT",          //Shifts the position of replaceable parameters in batch files.
                //"SHUTDOWN",       //Allows proper local or remote shutdown of machine.
                //"SORT",           //Sorts input.
                "START",          //Starts a separate window to run a specified program or command.
                //"SUBST",          //Associates a path with a drive letter.
                "SYSTEMINFO",     //Displays machine specific properties and configuration.
                "TASKLIST",       //Displays all currently running tasks including services.
                //"TASKKILL",       //Kill or stop a running process or application.
                "TIME",           //Displays or sets the system time.
                "TITLE",          //Sets the window title for a CMD.EXE session.
                "TREE",           //Graphically displays the directory structure of a drive or path.
                "TYPE",           //Displays the contents of a text file.
                "VER",            //Displays the Windows version.
                //"VERIFY",         //Tells Windows whether to verify that your files are written correctly to a disk.
                "VOL",            //Displays a disk volume label and serial number.
                "XCOPY",          //Copies files and directory trees.
                "WMIC"           //Displays WMI information inside interactive command shell.
            };

            foreach (string item in lstWhiteList)
            {
                if (commandText.ToUpper().Contains(item))
                {
                    isRes = true;
                    break;
                }
                else
                {
                    continue;
                }
            }
            return isRes;
        }

        /// <summary>
        /// Executes one command through the array-based command runner.
        /// </summary>
        /// <param name="commandText">The command text to submit.</param>
        /// <returns>The captured standard output or the exception message returned by the runner.</returns>
        private string ExeCommand(string commandText)
        {
            return ExeCommand(new string[] { commandText });
        }
        /// <summary>
        /// Starts the platform command interpreter, writes the supplied commands, and captures
        /// standard output. Process-start and execution failures are converted to the returned text.
        /// </summary>
        /// <param name="commandTexts">The command lines to write before sending the exit command.</param>
        /// <returns>The captured standard output, or the exception message when execution fails.</returns>
        private string ExeCommand(string[] commandTexts)
        {
            Process p = new Process();
            p.StartInfo.FileName = "cmd.exe";
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.RedirectStandardInput = true;
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.RedirectStandardError = true;
            p.StartInfo.CreateNoWindow = true;
            string strOutput = null;
            try
            {
                p.Start();
                foreach (string item in commandTexts)
                {
                    p.StandardInput.WriteLine(item);
                }
                p.StandardInput.WriteLine("exit");
                strOutput = p.StandardOutput.ReadToEnd();
                //strOutput = Encoding.UTF8.GetString(Encoding.Default.GetBytes(strOutput));
                p.WaitForExit();
                p.Close();
            }
            catch (Exception e)
            {
                strOutput = e.Message;
            }
            return strOutput;
        }

        /// <summary>
        /// Executes a filtered terminal command through the module's legacy command runner
        /// and returns the captured process output in the standard function response.
        /// </summary>
        /// <param name="request">The command-line request supplied by the function renderer.</param>
        /// <returns>A response containing command output or a failure message when the command is rejected.</returns>
        [FunctionRender(typeof(TerminalResource), "Function.Terminal.Command.Name", "Function.Terminal.Command.Description", typeof(Register))]
        public async Task<StringAppResponse> Run(Terminal_RunRequest request)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                logger.Append("开始运行 Terminal");

                var upperCmd = request.CommandLine.ToUpper();
                switch (upperCmd)
                {
                    case "NCF RELEASE"://Legacy comment translated to English.
                        break;
                    case "NCF DEVELOP"://Legacy comment translated to English.
                        break;
                    default:
                        //Legacy comment translated to English.
                        if (!CommandFilter(request.CommandLine))
                        {
                            logger.Append("命令不在允许范围之内");
                            response.Success = false;
                            response.Data = "操作失败！";
                            return null;
                        }

                        string strExecRes = string.Empty;
                        if (!string.IsNullOrEmpty(request.CommandLine))
                        {
                            strExecRes = ExeCommand($"{request.CommandLine}");
                        }
                        else
                        {
                            strExecRes = ExeCommand($"dir");
                        }

                        logger.Append(strExecRes);
                        response.Data = "操作成功！";

                        if (!string.IsNullOrEmpty(strExecRes))
                        {
                            response.Data += Environment.CommandLine + strExecRes;
                        }

                        break;
                }
                return null;
            }, saveLogAfterFinished: true);
        }

        #endregion
#endif

    }
}
