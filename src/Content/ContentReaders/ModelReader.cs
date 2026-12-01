#region License
/* FNA - XNA4 Reimplementation for Desktop Platforms
 * Copyright 2009-2024 Ethan Lee and the MonoGame Team
 *
 * Released under the Microsoft Public License.
 * See LICENSE for details.
 */
#endregion

#region Using Statements
using System.Collections.Generic;

using Microsoft.Xna.Framework.Graphics;
#endregion

namespace Microsoft.Xna.Framework.Content
{
	internal class ModelReader : ContentTypeReader<Model>
	{
		#region Public Constructor

		public ModelReader()
		{
		}

		#endregion

		#region Private Bone Helper Method

		private static int ReadBoneReference(ContentReader reader, uint boneCount)
		{
			uint boneId;
			// Read the bone ID, which may be encoded as either an 8 or 32 bit value.
			if (boneCount < 255)
			{
				boneId = reader.ReadByte();
			}
			else
			{
				boneId = reader.ReadUInt32();
			}
			if (boneId != 0)
			{
				return (int) (boneId - 1);
			}

			return -1;
		}

		private Model ReadLegacyXna31(ContentReader reader, Model existingInstance)
		{
			if (existingInstance != null)
				throw new ContentLoadException("Reading an existing XNA 3.1 model is not supported");

			uint boneCount = reader.ReadUInt32();
			ModelBone[] bones = new ModelBone[boneCount];
			for (uint i = 0; i < boneCount; i += 1)
			{
				string name = reader.ReadObject<string>();
				Matrix matrix = reader.ReadMatrix();
				bones[i] = new ModelBone { Transform = matrix, Index = (int) i, Name = name };
			}
			for (uint i = 0; i < boneCount; i += 1)
			{
				ModelBone bone = bones[i];
				int parentIndex = ReadBoneReference(reader, boneCount);
				if (parentIndex != -1) bone.Parent = bones[parentIndex];
				uint childCount = reader.ReadUInt32();
				ModelBone[] children = new ModelBone[childCount];
				for (uint j = 0; j < childCount; j += 1)
				{
					int childIndex = ReadBoneReference(reader, boneCount);
					if (childIndex != -1) children[j] = bones[childIndex];
				}
				bone.Children = new ModelBoneCollection(children);
			}

			int declarationCount = reader.ReadInt32();
			if (declarationCount <= 0 || declarationCount > 64)
				throw new ContentLoadException("Invalid XNA 3.1 model declaration count");
			VertexDeclaration[] declarations = new VertexDeclaration[declarationCount];
			for (int i = 0; i < declarationCount; i += 1)
				declarations[i] = reader.ReadObject<VertexDeclaration>();

			int meshCount = reader.ReadInt32();
			if (meshCount < 0 || meshCount > 100000)
				throw new ContentLoadException("Invalid XNA 3.1 model mesh count");
			ModelMesh[] meshes = new ModelMesh[meshCount];
			GraphicsDevice device = reader.ContentManager.GetGraphicsDevice();

			for (int i = 0; i < meshCount; i += 1)
			{
				string name = reader.ReadObject<string>();
				int parentBoneIndex = ReadBoneReference(reader, boneCount);
				BoundingSphere boundingSphere = reader.ReadBoundingSphere();
				reader.legacyVertexDeclaration = declarations[0];
				VertexBuffer vertexBuffer = reader.ReadObject<VertexBuffer>();
				reader.legacyVertexDeclaration = null;
				IndexBuffer indexBuffer = reader.ReadObject<IndexBuffer>();
				object meshTag = reader.ReadObject<object>();
				int partCount = reader.ReadInt32();
				if (partCount <= 0 || partCount > 100000)
					throw new ContentLoadException("Invalid XNA 3.1 model part count");

				ModelMeshPart[] parts = new ModelMeshPart[partCount];
				for (int j = 0; j < partCount; j += 1)
				{
					reader.ReadInt32(); // stream offset; RD models use stream 0
					int baseVertex = reader.ReadInt32();
					int numVertices = reader.ReadInt32();
					int startIndex = reader.ReadInt32();
					int primitiveCount = reader.ReadInt32();
					reader.ReadInt32(); // vertex declaration index; RD models use declaration 0
					object partTag = reader.ReadObject<object>();
					ModelMeshPart part = new ModelMeshPart {
						VertexOffset = baseVertex,
						NumVertices = numVertices,
						StartIndex = startIndex,
						PrimitiveCount = primitiveCount,
						Tag = partTag,
						VertexBuffer = vertexBuffer,
						IndexBuffer = indexBuffer
					};
					int partIndex = j;
					reader.ReadSharedResource<Effect>(effect => parts[partIndex].Effect = effect);
					parts[j] = part;
				}
				ModelMesh mesh = new ModelMesh(device, parts);
				mesh.Tag = meshTag;
				mesh.Name = name;
				mesh.ParentBone = bones[parentBoneIndex];
				mesh.ParentBone.AddMesh(mesh);
				mesh.BoundingSphere = boundingSphere;
				meshes[i] = mesh;
			}

			int rootBoneIndex = ReadBoneReference(reader, boneCount);
			object modelTag = reader.ReadObject<object>();
			Model model = new Model(device, bones, meshes);
			model.Root = bones[rootBoneIndex];
			model.Tag = modelTag;
			return model;
		}

		#endregion

		#region Protected Read Method

		protected internal override Model Read(ContentReader reader, Model existingInstance)
		{
			if (reader.version < 5)
			{
				return ReadLegacyXna31(reader, existingInstance);
			}

			// Read the bone names and transforms.
			uint boneCount = reader.ReadUInt32();
			ModelBone[] bones = new ModelBone[boneCount];
			for (uint i = 0; i < boneCount; i += 1)
			{
				string name = reader.ReadObject<string>();
				Matrix matrix = reader.ReadMatrix();
				bones[i] = new ModelBone {
					Transform = matrix,
					Index = (int) i,
					Name = name
				};
			}
			// Read the bone hierarchy.
			for (int i = 0; i < boneCount; i += 1)
			{
				ModelBone bone = bones[i];
				// Read the parent bone reference.
				int parentIndex = ReadBoneReference(reader, boneCount);
				if (parentIndex != -1)
				{
					bone.Parent = bones[parentIndex];
				}
				// Read the child bone references.
				ModelBone[] children = new ModelBone[reader.ReadUInt32()];
				if (children.Length != 0)
				{
					for (uint j = 0; j < children.Length; j += 1)
					{
						int childIndex = ReadBoneReference(reader, boneCount);
						if (childIndex != -1)
						{
							children[j] = bones[childIndex];
						}
					}
				}
				bone.Children = new ModelBoneCollection(children);
			}

			// Read the mesh data.
			int meshCount = reader.ReadInt32();
			ModelMesh[] meshes = existingInstance == null ? new ModelMesh[meshCount] : null;

			GraphicsDevice device = reader.ContentManager.GetGraphicsDevice();

			for (int i = 0; i < meshCount; i += 1)
			{
				string name = reader.ReadObject<string>();
				int parentBoneIndex = ReadBoneReference(reader, boneCount);
				BoundingSphere boundingSphere = reader.ReadBoundingSphere();

				// Tag
				object meshTag = reader.ReadObject<object>();

				// Read the mesh part data.
				int partCount = reader.ReadInt32();

				ModelMeshPart[] parts = new ModelMeshPart[partCount];

				for (uint j = 0; j < partCount; j += 1)
				{
					ModelMeshPart part;
					if (existingInstance != null)
					{
						part = existingInstance.Meshes[i].MeshParts[(int) j];
					}
					else
					{
						part = new ModelMeshPart();
					}

					part.VertexOffset = reader.ReadInt32();
					part.NumVertices = reader.ReadInt32();
					part.StartIndex = reader.ReadInt32();
					part.PrimitiveCount = reader.ReadInt32();

					// Tag
					part.Tag = reader.ReadObject<object>();

					parts[j] = part;

					int jj = (int) j;
					reader.ReadSharedResource<VertexBuffer>(
						delegate (VertexBuffer v)
						{
							parts[jj].VertexBuffer = v;
						}
					);
					reader.ReadSharedResource<IndexBuffer>(
						delegate (IndexBuffer v)
						{
							parts[jj].IndexBuffer = v;
						}
					);
					reader.ReadSharedResource<Effect>(
						delegate (Effect v)
						{
							parts[jj].Effect = v;
						}
					);
				}
				if (existingInstance != null)
				{
					continue;
				}
				ModelMesh mesh = new ModelMesh(device, parts);
				mesh.Tag = meshTag;
				mesh.Name = name;
				mesh.ParentBone = bones[parentBoneIndex];
				mesh.ParentBone.AddMesh(mesh);
				mesh.BoundingSphere = boundingSphere;
				meshes[i] = mesh;
			}
			if (existingInstance != null)
			{
				// Read past remaining data and return existing instance
				ReadBoneReference(reader, boneCount);
				reader.ReadObject<object>();
				return existingInstance;
			}
			// Read the final pieces of model data.
			int rootBoneIndex = ReadBoneReference(reader, boneCount);
			Model model = new Model(device, bones, meshes);
			model.Root = bones[rootBoneIndex];
			// Tag?
			model.Tag = reader.ReadObject<object>();
			return model;
		}

		#endregion
	}
}
