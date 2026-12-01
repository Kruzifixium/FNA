#region License
/* FNA - XNA4 Reimplementation for Desktop Platforms
 * Copyright 2009-2024 Ethan Lee and the MonoGame Team
 *
 * Released under the Microsoft Public License.
 * See LICENSE for details.
 */

/* Derived from code by the Mono.Xna Team (Copyright 2006).
 * Released under the MIT License. See monoxna.LICENSE for details.
 */
#endregion

#region Using Statements
using Microsoft.Xna.Framework.Graphics;
#endregion

namespace Microsoft.Xna.Framework.Content
{
	class VertexBufferReader : ContentTypeReader<VertexBuffer>
	{
		#region Protected Read Method

		protected internal override VertexBuffer Read(
			ContentReader input,
			VertexBuffer existingInstance
		) {
			VertexDeclaration declaration;
			int vertexCount;
			byte[] data;
			if (input.version < 5)
			{
				declaration = input.legacyVertexDeclaration ?? throw new ContentLoadException("Legacy XNA model vertex declaration was not provided");
				int dataSize = input.ReadInt32();
				if (dataSize <= 0 || dataSize % declaration.VertexStride != 0)
					throw new ContentLoadException("Invalid legacy XNA model vertex buffer size");
				vertexCount = dataSize / declaration.VertexStride;
				data = input.ReadBytes(dataSize);
			}
			else
			{
				declaration = input.ReadRawObject<VertexDeclaration>();
				vertexCount = (int) input.ReadUInt32();
				data = input.ReadBytes(vertexCount * declaration.VertexStride);
			}

			VertexBuffer buffer = new VertexBuffer(
				input.ContentManager.GetGraphicsDevice(),
				declaration,
				vertexCount,
				BufferUsage.None
			);
			buffer.SetData(data);
			return buffer;
		}

		#endregion
	}
}
