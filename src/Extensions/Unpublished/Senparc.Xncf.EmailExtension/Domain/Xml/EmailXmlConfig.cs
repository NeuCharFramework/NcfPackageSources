/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: EmailXmlConfig.cs
    File description: EmailXmlConfig related implementation

    Created by: Senparc - 20211221

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.12.16 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.12.16.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Config;
using Senparc.Ncf.Core.Enums;
using Senparc.Xncf.EmailExtension.Domain.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace Senparc.Xncf.EmailExtension.Domain.Xml
{
    public partial class EmailXmlConfig
    {
        #region Email

        private const string EMAIL_PATH = "~/App_Data/email.config";

        /// <summary>
        /// Loads all email template configurations from the module XML file.
        /// </summary>
        /// <returns>The configured email templates.</returns>
        public static List<XmlConfig_Email> GetEmailConfigs()
        {
            XElement xml = XmlConfig.GetXElement(EMAIL_PATH);

            List<XmlConfig_Email> listConfig =
                (from x in xml.Elements("MailConfig")
                 select new XmlConfig_Email
                 {
                     ToUse = x.Element("ToUse").Value,
                     Subject = x.Element("Subject").Value,
                     Body = x.Element("Body").Value,
                     Holders = x.Element("Holders").Value,
                     UpdateTime = DateTime.Parse(x.Element("UpdateTime").Value)
                 }).ToList();
            return listConfig;
        }

        /// <summary>
        /// Loads all email template configurations from the module XML file.
        /// </summary>
        /// <returns>The configured email templates.</returns>
        public static XmlConfig_Email GetEmailConfig(SendEmailType toUse)
        {
            string filename = XmlConfig.GetMapPath(EMAIL_PATH);
            XElement xml = XElement.Load(filename);
            XElement configNode = xml.Elements("MailConfig").First(z => z.Element("ToUse").Value == toUse.ToString());
            return new XmlConfig_Email()
            {
                ToUse = configNode.Element("ToUse").Value,
                Subject = configNode.Element("Subject").Value,
                Body = configNode.Element("Body").Value,
                Holders = configNode.Element("Holders").Value,
                UpdateTime = DateTime.Parse(configNode.Element("UpdateTime").Value)
            };
        }

        /// <summary>
        /// Saves or replaces one email template and writes a timestamped backup file.
        /// </summary>
        /// <param name="config">The email template configuration to persist.</param>
        /// <returns><see langword="true"/> after the XML and backup files are written.</returns>
        public static bool SaveEmailConfig(XmlConfig_Email config)
        {
            try
            {
                string filename = XmlConfig.GetMapPath(EMAIL_PATH);
                XElement xml = XElement.Load(filename);
                XElement oldConfigElement = xml.Elements("MailConfig").FirstOrDefault(x => x.Element("ToUse").Value == config.ToUse);
                XElement newConfigElement = new XElement("MailConfig",
                                                new XElement("ToUse", config.ToUse),
                                                new XElement("Subject", config.Subject),
                                                new XElement("Body", new XCData(config.Body)),
                                                new XElement("Holders", config.Holders),
                                                new XElement("UpdateTime", DateTime.Now.ToString())
                                                );

                if (oldConfigElement == null)
                {
                    xml.Add(newConfigElement);
                }
                else
                {
                    oldConfigElement.ReplaceNodes(newConfigElement.Elements());
                }

                xml.Save(filename);

                //Legacy comment translated to English.
                string newPath = Path.Combine(Path.GetDirectoryName(filename), "email_bak");
                string newFileName = Path.GetFileName(filename) +
                                     $".bak.{DateTime.Now:yyyy-MM-dd-HH-mm-ss}.{config.ToUse}.config";
                xml.Save(Path.Combine(newPath, newFileName));
                return true;
            }
            catch
            {
                throw;
                //return false;
            }
        }
        #endregion
    }


}
